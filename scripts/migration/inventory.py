#!/usr/bin/env python3
"""Inventory of the frozen Java/Quarkus app, per bounded context (EP-009-S05).

Counts and lists domain/application classes, .feature folders, HTTP routes
(JAX-RS) and Svelte screens, and writes a checklist Markdown file.

Classes and routes are attributed to their context by package name. Feature
folders and screens carry no context in the source tree: they are attributed
with the FEATURE_CONTEXT / SCREEN_CONTEXT tables below (a judgement call,
adjust there; anything unlisted lands in "unassigned").

Usage: inventory.py [--root REPO] [--output docs/migration/inventory.md]
"""
import argparse
import re
import sys
from collections import defaultdict
from pathlib import Path

CONTEXTS = ["shared", "contract", "design", "proposal", "teamcontext", "traffic"]
UNASSIGNED = "unassigned"
BASE = "io/github/qa/foundry"

FEATURE_CONTEXT = {
    "languages": "shared",
    "contract-audit": "contract", "contract-compatibility": "contract", "contract-correction": "contract",
    "api-ownership": "contract", "declared-errors": "contract", "boundaries-partitions": "contract",
    "contract-from-traffic": "traffic", "contract-traffic-coverage": "traffic", "har-import": "traffic",
    "traffic-deduplication": "traffic", "traffic-dictionary-values": "traffic", "traffic-reception": "traffic",
    "traffic-workflows": "traffic", "path-patterns": "traffic", "field-divergences": "traffic",
    "divergence-follow-up": "traffic", "unstable-and-masked-fields": "traffic",
    "ai-gap-filling": "design", "ai-output-reuse": "design", "ai-provider-administration": "design",
    "algorithm-catalogue": "design", "arazzo-examples": "design", "nominal-examples": "design",
    "generate-scenarios": "design", "microcks-contracts": "design", "pipeline-generation": "design",
    "value-resolution": "design", "llm-simulation": "design", "flow-binding": "design",
    "gherkin-traceability": "design", "scenario-workflows": "design", "resource-lifecycle": "design",
    "confidence-score": "design", "delivery-preview": "design", "github-repositories": "design",
    "azure-devops-repositories": "design",
    "proposal-review": "proposal", "open-proposals": "proposal", "pull-request-delivery": "proposal",
    "automatic-acceptance": "proposal", "automatic-merge": "proposal", "decision-journal": "proposal",
    "coverage": "proposal",
    "team-folder-editing": "teamcontext", "team-memory": "teamcontext", "team-skills": "teamcontext",
    "team-space": "teamcontext", "space-settings": "teamcontext", "first-launch": "teamcontext",
    "dictionaries": "teamcontext",
}

SCREEN_CONTEXT = {
    "Audit": "contract", "AuditCorrection": "contract", "CompatibilityDifferences": "contract",
    "SourceContracts": "contract",
    "Generate": "design", "Sources": "design", "Workflows": "design", "Admin": "design",
    "Review": "proposal", "Preview": "proposal", "Overview": "proposal", "overview": "proposal",
    "Context": "teamcontext", "Settings": "teamcontext", "Onboarding": "teamcontext",
    "Divergences": "traffic", "PathPatterns": "traffic", "divergences": "traffic",
    "shell": "shared",
}

# Packages of foundry-app without a context of their own (judgement call).
APP_PACKAGE_CONTEXT = {"workflows": "design", "settings": "teamcontext"}

VERBS = ("GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS")
ANNOTATION = re.compile(r"^\s*@(Path|GET|POST|PUT|DELETE|PATCH|HEAD|OPTIONS|Produces|Consumes)\b(?:\(([^)]*)\))?", re.M)
MEDIA = {"APPLICATION_JSON": "application/json", "TEXT_PLAIN": "text/plain", "TEXT_HTML": "text/html",
         "APPLICATION_OCTET_STREAM": "application/octet-stream", "MULTIPART_FORM_DATA": "multipart/form-data",
         "APPLICATION_XML": "application/xml", "TEXT_EVENT_STREAM": "text/event-stream",
         "APPLICATION_FORM_URLENCODED": "application/x-www-form-urlencoded"}


def java_files(directory):
    return sorted(directory.rglob("*.java")) if directory.is_dir() else []


def context_of_package(path, layer_root):
    parts = path.relative_to(layer_root).parts
    return parts[0] if len(parts) > 1 and parts[0] in CONTEXTS else None


def classes(root, layer, module):
    """Classes (one top-level type per .java file) per context."""
    layer_root = root / module / "src/main/java" / BASE / layer
    found = defaultdict(list)
    for file in java_files(layer_root):
        context = context_of_package(file, layer_root)
        if context:
            found[context].append(file.stem)
    return {context: sorted(names) for context, names in found.items()}


# The Java folder a feature file lived in, when it is not the file's own name (the features moved into the .NET tree).
FEATURE_FOLDER = {
    "api-owner-unknown": "api-ownership",
    "example-editor": "proposal-review",
    "review-decisions": "proposal-review",
    "nominal-examples-zip": "nominal-examples",
    "pull-request-from-review": "pull-request-delivery",
    "reception-without-hindrance": "traffic-reception",
    "workflow-links": "scenario-workflows",
}


def features(root):
    """The features by context: those of the .NET test project and those still to port (dotnet/features-to-port/)."""
    found = defaultdict(dict)
    for base in (root / "dotnet/tests/Foundry.UnitTest", root / "dotnet/features-to-port"):
        if base.is_dir():
            for file in base.rglob("*.feature"):
                folder = FEATURE_FOLDER.get(file.stem, file.stem)
                found[FEATURE_CONTEXT.get(folder, UNASSIGNED)].setdefault(folder, []).append(file.name)
    return {context: [(folder, sorted(files)) for folder, files in sorted(folders.items())]
            for context, folders in found.items()}


def media_types(arguments):
    if not arguments:
        return []
    found = []
    for token in re.findall(r'"([^"]+)"|MediaType\.(\w+)', arguments):
        found.append(token[0] if token[0] else MEDIA.get(token[1], token[1]))
    return found


def inline_media_constants(text):
    """Replaces @Produces(NAME) / @Consumes(NAME) by the value of a String constant of the same file."""
    constants = dict(re.findall(r'static\s+final\s+String\s+(\w+)\s*=\s*"([^"]*)"', text))
    def quoted(match):
        name = match.group(2)
        return f'@{match.group(1)}("{constants[name]}")' if name in constants else match.group(0)
    return re.sub(r'@(Produces|Consumes)\((\w+)\)', quoted, text)


def path_value(arguments):
    match = re.search(r'"([^"]*)"', arguments or "")
    return match.group(1) if match else ""


def join_paths(*segments):
    cleaned = [s.strip("/") for s in segments if s and s.strip("/")]
    return "/" + "/".join(cleaned)


def routes_of(text, file):
    """Routes of one JAX-RS resource: [(verb, path, produces, consumes, file, signature)]."""
    text = inline_media_constants(text)
    class_start = re.search(r"^\s*(?:public\s+|final\s+|abstract\s+)*(?:class|interface)\s", text, re.M)
    header = text[:class_start.start()] if class_start else ""
    body = text[class_start.start():] if class_start else text
    class_path, class_produces, class_consumes = "", [], []
    for name, arguments in ANNOTATION.findall(header):
        if name == "Path":
            class_path = path_value(arguments)
        elif name == "Produces":
            class_produces = media_types(arguments)
        elif name == "Consumes":
            class_consumes = media_types(arguments)
    found = []
    pending = {"verb": None, "path": "", "produces": None, "consumes": None}
    lines = body.splitlines()
    index = 0
    while index < len(lines):
        match = ANNOTATION.match(lines[index])
        if match:
            name, arguments = match.groups()
            if name in VERBS:
                pending["verb"] = name
            elif name == "Path":
                pending["path"] = path_value(arguments)
            elif name == "Produces":
                pending["produces"] = media_types(arguments)
            elif name == "Consumes":
                pending["consumes"] = media_types(arguments)
        elif pending["verb"] and re.match(r"^\s*(?:public|protected|private|[\w<>\[\], ?.]+\s+\w+\s*\()", lines[index]) \
                and not lines[index].lstrip().startswith("@"):
            signature = lines[index]
            for follow in lines[index + 1:index + 12]:
                if re.search(r"[{;]\s*$", signature):
                    break
                signature += " " + follow.strip()
            found.append((pending["verb"], join_paths(class_path, pending["path"]),
                          pending["produces"] if pending["produces"] is not None else class_produces,
                          pending["consumes"] if pending["consumes"] is not None else class_consumes, file,
                          " ".join(signature.split())))
            pending = {"verb": None, "path": "", "produces": None, "consumes": None}
        elif not lines[index].strip().startswith("@") and re.search(r"[;{]\s*$", lines[index]):
            pending = {"verb": None, "path": "", "produces": None, "consumes": None}
        index += 1
    return found


def routes(root):
    """Routes per context (package of the resource under foundry-app)."""
    return {c: sorted(set(r[:5] for r in v), key=lambda r: (r[1], r[0])) for c, v in all_routes(root).items()}


def all_routes(root):
    """Routes with their method signature, per context."""
    app_root = root / "foundry-app/src/main/java" / BASE / "app"
    found = defaultdict(list)
    for file in java_files(app_root):
        text = file.read_text(encoding="utf-8")
        if "@Path" not in text:
            continue
        package = file.relative_to(app_root).parts[0] if len(file.relative_to(app_root).parts) > 1 else ""
        context = package if package in CONTEXTS else APP_PACKAGE_CONTEXT.get(package, UNASSIGNED)
        found[context].extend(routes_of(text, file.name))
    return {c: [(v_, p, tuple(pr), tuple(co), f, sig) for v_, p, pr, co, f, sig in v] for c, v in found.items()}


def screens(root):
    base = root / "foundry-app/src/main/webui/src/screens"
    found = defaultdict(list)
    if base.is_dir():
        for file in sorted(base.rglob("*.svelte")):
            relative = file.relative_to(base)
            key = relative.parts[0] if len(relative.parts) > 1 else file.stem
            found[SCREEN_CONTEXT.get(key, UNASSIGNED)].append(relative.as_posix())
    return dict(found)


def render(root):
    domain = classes(root, "domain", "foundry-domain")
    application = classes(root, "application", "foundry-application")
    feature_map = features(root)
    route_map = routes(root)
    screen_map = screens(root)
    columns = CONTEXTS + [UNASSIGNED]

    def size(mapping, context):
        return len(mapping.get(context, []))

    out = ["# Java inventory by bounded context", "",
           "Generated by `scripts/migration/inventory.py`; do not edit by hand. "
           "Classes and routes are attributed by package; feature folders and screens by the tables of the script "
           "(heuristic). Tick a box when the item is migrated and proven by parity.", "",
           "## Summary", "",
           "| Context | Domain classes | Application classes | Feature folders | .feature files | Routes | Screens |",
           "|---|---:|---:|---:|---:|---:|---:|"]
    totals = [0] * 6
    for context in columns:
        row = [size(domain, context), size(application, context), size(feature_map, context),
               sum(len(files) for _, files in feature_map.get(context, [])),
               size(route_map, context), size(screen_map, context)]
        if context == UNASSIGNED and not any(row):
            continue
        totals = [a + b for a, b in zip(totals, row)]
        out.append(f"| {context} | " + " | ".join(map(str, row)) + " |")
    out.append("| **total** | " + " | ".join(f"**{t}**" for t in totals) + " |")
    out.append("")
    for context in columns:
        if context == UNASSIGNED and not any(m.get(context) for m in (feature_map, route_map, screen_map)):
            continue
        out += [f"## {context}", ""]
        out += [f"### Feature folders ({size(feature_map, context)})", ""]
        out += [f"- [ ] `{folder}` ({', '.join(files)})" for folder, files in feature_map.get(context, [])] or ["_none_"]
        out += ["", f"### HTTP routes ({size(route_map, context)})", ""]
        for verb, path, produces, consumes, file in route_map.get(context, []):
            media = "".join(f" produces={','.join(produces)}" if produces else "") + \
                    "".join(f" consumes={','.join(consumes)}" if consumes else "")
            out.append(f"- [ ] `{verb} {path}` ({file}{media})")
        if not route_map.get(context):
            out.append("_none_")
        out += ["", f"### Screens ({size(screen_map, context)})", ""]
        out += [f"- [ ] `{screen}`" for screen in screen_map.get(context, [])] or ["_none_"]
        out += ["", f"### Domain classes ({size(domain, context)})", ""]
        out += [", ".join(f"`{n}`" for n in domain.get(context, [])) or "_none_"]
        out += ["", f"### Application classes ({size(application, context)})", ""]
        out += [", ".join(f"`{n}`" for n in application.get(context, [])) or "_none_", ""]
    return "\n".join(out)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--output", type=Path, default=None)
    args = parser.parse_args(argv)
    output = args.output or args.root / "docs/migration/inventory.md"
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(render(args.root) + "\n", encoding="utf-8")
    print(f"written {output}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
