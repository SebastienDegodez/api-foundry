#!/usr/bin/env python3
"""Plans (and with --apply performs) the folder layout of Foundry.Domain and Foundry.Application.

Domain, per context (first folder under the project):
  root           aggregates, typed ids of aggregates, I*.cs (repositories, policy interfaces)
  Entities/      mutable classes owned by an aggregate
  ValueObjects/  records, enums, small immutable types, collections of values
  Exceptions/    *Exception
  Services/      static classes, stateless services, implementations of a context interface
Application, per feature folder (and per Shared/<Feature>):
  <UseCase>/     X UseCase.cs, its *Query/*Command and the *ViewModel only that use case returns
  root           ports (I*.cs), exceptions and helpers shared by several use cases

Namespaces never change, so a move needs no content edit. Only `git mv` is ever run.
Overrides: scripts/migration/layout-overrides.txt, lines `path -> target` (see that file).
"""
import argparse
import os
import re
import subprocess
import sys
from collections import Counter, OrderedDict

SKIP_PARTS = {"bin", "obj"}
DECL = re.compile(
    r"^\s*(?:public|internal)\s+(?:(?:sealed|static|abstract|partial|readonly|file)\s+)*"
    r"(class|record\s+struct|record|struct|enum|interface)\s+(\w+)", re.M)
SERVICE_SUFFIX = ("Classifier", "Reader", "Calculator", "Matcher", "Checker", "Parser", "Scanner", "Service", "Builder")
FIELD = re.compile(
    r"^\s*(?:private|internal|protected)\s+(?!readonly\b|const\b|static\b)[\w<>\[\],?.]+\s+\w+\s*(?:=(?!>)[^;]*)?;\s*$", re.M)
SETTER = re.compile(r"\{\s*get;\s*(?:private\s+)?set;\s*\}")


class Item:
    def __init__(self, path, project, context, name):
        self.path, self.project, self.context, self.name = path, project, context, name
        self.target = None      # folder relative to the context ("" is the root)
        self.reason = ""
        self.confidence = "high"

    @property
    def canon(self):
        return "/".join(p for p in (self.project, self.context, self.name) if p)

    def target_dir(self):
        return "/".join(p for p in (self.project_dir, self.context, self.target) if p)


def read(root, rel):
    with open(os.path.join(root, rel), encoding="utf-8-sig") as handle:
        return handle.read()


def context_of(project, parts):
    """parts: path components under the project. Returns (context, filename) or None for a root file."""
    if len(parts) < 2:
        return None
    if project == "Foundry.Application" and parts[0] == "Shared" and len(parts) > 2:
        return "Shared/" + parts[1], parts[-1]
    return parts[0], parts[-1]


def collect(root, src):
    items = []
    for project in ("Foundry.Domain", "Foundry.Application"):
        base = os.path.join(root, src, project)
        for folder, dirs, files in os.walk(base):
            dirs[:] = sorted(d for d in dirs if d not in SKIP_PARTS)
            for file in sorted(files):
                if not file.endswith(".cs"):
                    continue
                rel = os.path.relpath(os.path.join(folder, file), base).replace(os.sep, "/")
                parts = rel.split("/")
                found = context_of(project, parts)
                if found is None or "Marker" in file:
                    continue
                item = Item(f"{src}/{project}/{rel}", project, found[0], found[1])
                item.project_dir = f"{src}/{project}"
                items.append(item)
    return items


def declaration(text, name):
    """(kind, name, header) of the type named like the file, else the first one."""
    found = list(DECL.finditer(text))
    if not found:
        return None
    chosen = next((m for m in found if m.group(2) == name), found[0])
    header = text[chosen.end():]
    header = re.split(r"[{;]|=>", header, maxsplit=1)[0]
    while True:
        stripped = re.sub(r"\([^()]*\)", "", header)
        if stripped == header:
            break
        header = stripped
    header = re.sub(r"<[^<>]*>", "", header)
    full = text[chosen.start():chosen.end()]
    return chosen.group(1).replace("  ", " "), chosen.group(2), header, full


def bases(header):
    if ":" not in header:
        return []
    return re.findall(r"\b\w+\b", header.split(":", 1)[1])


def is_mutable(text):
    return bool(FIELD.search(text)) or bool(SETTER.search(text))


def classify_domain(items, root, overrides):
    by_ctx = {}
    for it in items:
        by_ctx.setdefault(it.context, []).append(it)
    plural_ports = set()
    app_dir = os.path.join(root, items[0].project_dir.replace("Domain", "Application")) if items else None
    if app_dir and os.path.isdir(app_dir):
        for folder, _dirs, files in os.walk(app_dir):
            for file in files:
                m = re.fullmatch(r"I([A-Z]\w*?)s\.cs", file)
                if m:
                    plural_ports.add(m.group(1))
    for ctx, group in by_ctx.items():
        names = {it.name[:-3] for it in group}
        interfaces = set()
        info = {}
        for it in group:
            text = read(root, it.path)
            decl = declaration(text, it.name[:-3])
            info[it.path] = (text, decl)
            if decl and decl[0] == "interface":
                interfaces.add(decl[1])
        aggregates = {n for n in names if f"{n}Id" in names or f"I{n}Repository" in names}
        aggregates = {n for n in aggregates if n in names and info_kind(group, info, n) == "class"}
        for it in group:
            text, decl = info[it.path]
            stem = it.name[:-3]
            if decl is None:
                it.target, it.reason, it.confidence = "ValueObjects", "no type declaration found", "low"
                continue
            kind, tname, header, _full = decl
            ids = {f"{a}Id" for a in aggregates}
            if kind == "interface":
                it.target, it.reason = "", "interface: repository or policy received by aggregate methods"
            elif stem in aggregates:
                it.target, it.reason = "", "aggregate (typed id or repository found)"
            elif stem in ids:
                it.target, it.reason = "", f"typed id of aggregate {stem[:-2]}"
            elif tname.endswith("Exception") or "Exception" in bases(header):
                it.target, it.reason = "Exceptions", "exception"
            elif re.search(r"\bstatic\b[^\n]*\bclass\s+" + tname + r"\b", text):
                it.target, it.reason = "Services", "static class"
            elif kind == "enum":
                it.target, it.reason = "ValueObjects", "enum"
            elif kind.startswith("record") or kind == "struct":
                it.target, it.reason = "ValueObjects", "record"
                if re.fullmatch(r"\w+Id", stem):
                    it.confidence, it.reason = "medium", "record named *Id without an aggregate of that name (value, not an aggregate id)"
                if stem in plural_ports:
                    it.confidence = "low"
                    it.reason += "; named by an application port, may be an aggregate"
            else:
                classify_class(it, ctx, text, tname, header, aggregates, interfaces, names)
    for it in items:
        apply_override(it, overrides)


def info_kind(group, info, name):
    for it in group:
        if it.name == name + ".cs":
            decl = info[it.path][1]
            return "class" if decl and decl[0] == "class" and "record" not in decl[3] else (decl[0] if decl else None)
    return None


def classify_class(it, ctx, text, tname, header, aggregates, interfaces, names):
    implemented = [b for b in bases(header) if b in interfaces]
    if tname.endswith(SERVICE_SUFFIX):
        it.target, it.reason, it.confidence = "Services", "name says service (classifier, reader, matcher...)", "medium"
    elif implemented:
        it.target, it.reason, it.confidence = "Services", f"implements {implemented[0]} of the context", "medium"
    elif is_mutable(text) and aggregates:
        it.target, it.reason, it.confidence = "Entities", f"mutable state in a context with aggregate {sorted(aggregates)[0]}", "medium"
    elif is_mutable(text):
        it.target, it.reason, it.confidence = "ValueObjects", "mutable state but no aggregate in the context: unsure", "low"
    else:
        it.target, it.reason, it.confidence = "ValueObjects", "immutable class (value or collection of values)", "medium"


def classify_application(items, root, overrides):
    by_ctx = {}
    for it in items:
        by_ctx.setdefault(it.context, []).append(it)
    for ctx, group in by_ctx.items():
        texts = {it.path: read(root, it.path) for it in group}
        usecases = {}
        for it in group:
            if it.name.endswith("UseCase.cs"):
                usecases[it.name[:-len("UseCase.cs")]] = it
        refs = {}
        for it in group:
            stem = it.name[:-3]
            if stem.endswith("ViewModel"):
                refs[stem] = {o.name[:-3] for o in group if o is not it and re.search(r"\b" + stem + r"\b", texts[o.path])}
        uc_names = {u.name[:-3]: key for key, u in usecases.items()}

        def owners_of(stem, seen=()):
            result = set()
            for ref in refs.get(stem, ()):
                if ref in uc_names:
                    result.add(uc_names[ref])
                elif ref.endswith("ViewModel") and ref not in seen:
                    result |= owners_of(ref, seen + (stem,))
                elif ref.endswith(("Query", "Command")):
                    continue
                else:
                    result.add(None)   # a port or helper touches it: shared
            return result

        for it in group:
            stem = it.name[:-3]
            if stem.endswith("UseCase"):
                it.target, it.reason = stem[:-len("UseCase")], "use case"
            elif stem.endswith(("Query", "Command")):
                key = stem[:-len("Query")] if stem.endswith("Query") else stem[:-len("Command")]
                if key in usecases:
                    it.target, it.reason = key, f"{stem.rsplit(key, 1)[-1].lower() or 'query'} of {key}UseCase"
                else:
                    it.target, it.reason, it.confidence = "", "query/command without matching use case", "low"
            elif stem.endswith("ViewModel"):
                owner = owners_of(stem)
                if len(owner) == 1 and None not in owner:
                    key = next(iter(owner))
                    it.target, it.reason = key, f"view model returned only by {key}UseCase"
                elif not owner:
                    it.target, it.reason, it.confidence = "", "view model returned by no use case of the folder", "low"
                else:
                    it.target, it.reason = "", "view model shared by several use cases or ports"
            elif re.fullmatch(r"I[A-Z]\w*", stem):
                it.target, it.reason = "", "port"
            elif stem.endswith("Exception"):
                it.target, it.reason = "", "exception (kept at the folder root)"
            else:
                it.target, it.reason, it.confidence = "", "helper kept at the folder root", "medium"
    for it in items:
        apply_override(it, overrides)


def load_overrides(path):
    table = OrderedDict()
    if not path or not os.path.exists(path):
        return table
    with open(path, encoding="utf-8") as handle:
        for number, line in enumerate(handle, 1):
            line = line.split("#", 1)[0].strip()
            if not line:
                continue
            if "->" not in line:
                raise SystemExit(f"{path}:{number}: expected `path -> target`")
            left, right = (s.strip() for s in line.split("->", 1))
            table[canonical(left)] = right.strip("/")
    return table


def canonical(path):
    parts = path.replace("\\", "/").split("/")
    for i, part in enumerate(parts):
        if part in ("Foundry.Domain", "Foundry.Application"):
            found = context_of(part, parts[i + 1:])
            if found:
                return "/".join((part, found[0], found[1]))
    return path


def apply_override(it, overrides):
    if it.canon in overrides:
        target = overrides[it.canon]
        prefix = f"{it.project_dir}/{it.context}"
        if target.startswith(prefix + "/"):
            target = target[len(prefix) + 1:]
        elif target == prefix or target == ".":
            target = ""
        it.target, it.reason, it.confidence = target, "override (layout-overrides.txt)", "high"


def build_plan(root, src="dotnet/src", overrides_path=None):
    items = collect(root, src)
    overrides = load_overrides(overrides_path)
    domain = [i for i in items if i.project == "Foundry.Domain"]
    application = [i for i in items if i.project == "Foundry.Application"]
    if domain:
        classify_domain(domain, root, overrides)
    if application:
        classify_application(application, root, overrides)
    return domain + application


def current_dir(it):
    return os.path.dirname(it.path)


def destination(it):
    return f"{it.target_dir()}/{it.name}"


def moves(plan):
    return [it for it in plan if os.path.dirname(destination(it)) != current_dir(it)]


def label(it):
    return it.target or "(root)"


def render_table(plan):
    rows = [("current path", "target", "reason", "confidence")]
    for it in plan:
        rows.append((it.path, label(it) + ("" if os.path.dirname(destination(it)) != current_dir(it) else "  [placed]"), it.reason, it.confidence))
    widths = [max(len(r[i]) for r in rows) for i in range(4)]
    return "\n".join("  ".join(c.ljust(w) for c, w in zip(r, widths)).rstrip() for r in rows)


def render_markdown(plan):
    out = ["# Layout plan (dry run)", ""]
    todo = moves(plan)
    out.append(f"{len(plan)} files classified, {len(todo)} to move, {len(plan) - len(todo)} already placed.")
    out.append("")
    low = [it for it in plan if it.confidence == "low"]
    medium = [it for it in plan if it.confidence == "medium"]
    out.append(f"Confidence: {sum(1 for i in plan if i.confidence == 'high')} high, {len(medium)} medium, {len(low)} low.")
    out.append("")
    contexts = OrderedDict()
    for it in plan:
        contexts.setdefault((it.project, it.context), []).append(it)
    out.append("## Summary")
    out.append("")
    out.append("| Project | Context | Files | Targets |")
    out.append("|---|---|---|---|")
    for (project, ctx), group in contexts.items():
        counts = Counter(label(i) for i in group)
        out.append(f"| {project} | {ctx} | {len(group)} | " + ", ".join(f"{k}: {v}" for k, v in sorted(counts.items())) + " |")
    out.append("")
    if low:
        out.append("## Low confidence / please check")
        out.append("")
        out.append("| File | Target | Why |")
        out.append("|---|---|---|")
        for it in low:
            out.append(f"| `{it.canon}` | {label(it)} | {it.reason} |")
        out.append("")
    for (project, ctx), group in contexts.items():
        out.append(f"## {project} / {ctx}")
        out.append("")
        by_target = OrderedDict()
        for it in group:
            by_target.setdefault(label(it), []).append(it)
        for target, members in sorted(by_target.items()):
            out.append(f"### {target} ({len(members)})")
            out.append("")
            out.append("| File | Reason | Confidence |")
            out.append("|---|---|---|")
            for it in members:
                out.append(f"| {it.name} | {it.reason} | {it.confidence} |")
            out.append("")
    return "\n".join(out)


def apply(root, plan):
    done = 0
    for it in moves(plan):
        dst = destination(it)
        os.makedirs(os.path.join(root, os.path.dirname(dst)), exist_ok=True)
        subprocess.run(["git", "mv", it.path, dst], cwd=root, check=True)
        done += 1
    return done


def main(argv=None):
    here = os.path.dirname(os.path.abspath(__file__))
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--repo", default=os.path.abspath(os.path.join(here, "..", "..")), help="repository root")
    parser.add_argument("--src", default="dotnet/src", help="source folder relative to the repository")
    parser.add_argument("--overrides", default=os.path.join(here, "layout-overrides.txt"))
    parser.add_argument("--format", choices=("table", "md"), default="table")
    parser.add_argument("--apply", action="store_true", help="git mv every file that is not in place")
    args = parser.parse_args(argv)
    plan = build_plan(args.repo, args.src, args.overrides)
    if args.apply:
        print(f"{apply(args.repo, plan)} file(s) moved with git mv, {len(plan) - len(moves(plan))} left as they were")
    else:
        print(render_markdown(plan) if args.format == "md" else render_table(plan))
    return 0


if __name__ == "__main__":
    sys.exit(main())
