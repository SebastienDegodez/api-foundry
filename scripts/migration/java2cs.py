#!/usr/bin/env python3
"""First-pass Java to C# translation of domain and application classes (standard library only).

Deterministic and line based: it renames and reshapes the patterns that repeat in this code base and leaves a
`// TODO(java2cs): ...` comment on every construct it does not understand, so that the hand-written second pass
starts from compiling-shaped code instead of an empty file. It never guesses: what it cannot translate stays visible.

    java2cs.py [--accessors a,b] [-o OUTDIR] File.java...

With several files the record components and getters of all of them are known to each (`x.value()` becomes `x.Value`
even when `value` is declared in another file). Without -o, a single file goes to stdout.

What it does: package -> file-scoped namespace, imports -> usings (table), javadoc -> XML doc, `record` -> `sealed
record` (empty body -> `;`, compact constructor kept as a TODO comment), `final class` -> `sealed class`, enums (constant
arguments and bodies kept as comments), `Optional<T>` -> `T?`, `List.of(..)` -> `[..]`, simple streams -> LINQ,
equals/hashCode/toString of records and `@Override` dropped, `String`/`boolean`/... -> C# keywords, exceptions -> BCL
exceptions, getters -> properties, lambdas, `for (x : xs)` -> `foreach`, UPPER_SNAKE constants -> PascalCase, JUnit
assertions -> xUnit.
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

TODO = "// TODO(java2cs): "

NAMESPACES = [
    ("io.github.qa.foundry.domain.shared", "Foundry.Domain.SharedKernel"),
    ("io.github.qa.foundry.domain", "Foundry.Domain"),
    ("io.github.qa.foundry.application", "Foundry.Application"),
    ("io.github.qa.foundry.infrastructure", "Foundry.Infrastructure"),
]

# Segments of a package that are not simply capitalised.
SEGMENTS = {
    "teamspace": "TeamSpace", "teamcontext": "TeamContext", "deliverypreview": "DeliveryPreview",
    "decisionjournal": "DecisionJournal", "nominalexamples": "NominalExamples", "api": "Api", "port": "Port",
}

# Java imports that need a using (the others are covered by the implicit usings or have no counterpart).
IMPORT_USINGS = {
    "java.util.regex": "System.Text.RegularExpressions",
    "java.util.concurrent": "System.Collections.Concurrent",
    "java.time": "System",
    "java.net.URI": "System",
    "java.nio.file": "System.IO",
    "java.io": "System.IO",
    "java.text": "System.Globalization",
}
IMPLICIT_IMPORTS = {
    "java.util", "java.util.stream", "java.util.function", "java.lang", "java.util.Optional", "java.util.List",
    "java.util.Map", "java.util.Set", "java.util.Collection", "java.util.Objects", "java.util.Arrays",
    "java.util.Comparator", "java.util.Locale", "java.util.ArrayList", "java.util.HashMap", "java.util.BitSet",
}

EXCEPTIONS = {
    "IllegalArgumentException": "ArgumentException", "IllegalStateException": "InvalidOperationException",
    "RuntimeException": "Exception", "NullPointerException": "ArgumentNullException",
    "UnsupportedOperationException": "NotSupportedException", "NoSuchElementException": "InvalidOperationException",
    "IndexOutOfBoundsException": "ArgumentOutOfRangeException",
}
TYPES = {
    "String": "string", "boolean": "bool", "Boolean": "bool", "Integer": "int", "Long": "long", "Object": "object",
    "Character": "char", "Double": "double", "Pattern": "Regex",
}
COLLECTIONS = {
    "List": "IReadOnlyList", "Collection": "IReadOnlyCollection", "Set": "IReadOnlySet", "Map": "IReadOnlyDictionary",
}
# Java method -> C# member when the generic "capitalise the first letter" rule is wrong.
RENAMES = {
    "strip": "Trim", "stripLeading": "TrimStart", "stripTrailing": "TrimEnd", "toLowerCase": "ToLower",
    "toUpperCase": "ToUpper", "map": "Select", "filter": "Where", "flatMap": "SelectMany", "anyMatch": "Any",
    "allMatch": "All", "noneMatch": "NoneMatch", "findFirst": "FirstOrDefault", "toList": "ToList", "sorted": "OrderBy",
    "limit": "Take", "orElseThrow": "OrElseThrow", "toArray": "ToArray",
    "forEach": "ForEach", "hashCode": "GetHashCode", "mapToObj": "Select", "boxed": "Select", "peek": "Select",
    "reduce": "Aggregate",
}
JAVA_ONLY = ("Collectors.", "::", ".class", "switch (", "synchronized", "instanceof final", "Map.of", "Map.entry",
             "Stream.of", "Stream.concat", "IntStream", "Thread", "Pattern.", "String.format", ".formatted(",
             "orElseThrow(", "NoneMatch(", "Set.Of", "Map.Of", ".put(", ".putAll(", ".sort(")
KEYWORDS = {"return", "throw", "else", "new", "case", "yield", "assert", "if", "for", "while", "do", "try", "catch",
            "switch", "package", "import"}
MODIFIERS = r"(?:(?:public|protected|private|static|final|abstract|default|synchronized|transient|native)\s+)*"
TYPE = r"[\w.]+(?:<[^()]*?>)?(?:\[\])*"
LITERAL = re.compile(r"\x00\d+\x00|\d[\d_.]*[LlfFdD]?|true|false|'.'")


def pascal(name: str) -> str:
    if "_" in name or name.isupper():
        return "".join(part.capitalize() for part in name.lower().split("_") if part)
    return name[:1].upper() + name[1:]


def namespace_of(package: str) -> str:
    for prefix, target in NAMESPACES:
        if package == prefix or package.startswith(prefix + "."):
            rest = package[len(prefix):].strip(".")
            tail = ".".join(SEGMENTS.get(seg, seg.capitalize()) for seg in rest.split(".") if seg)
            return target + ("." + tail if tail else "")
    return ".".join(SEGMENTS.get(seg, seg.capitalize()) for seg in package.split("."))


def close_of(text: str, open_index: int) -> int:
    depth = 0
    for index in range(open_index, len(text)):
        depth += {"(": 1, ")": -1}.get(text[index], 0)
        if depth == 0:
            return index
    return -1


def rewrite_calls(text: str, name: str, rewrite) -> str:
    """Replaces every `.name(args)` by rewrite(args) (the dot is part of what is replaced)."""
    marker = "." + name + "("
    start = text.find(marker)
    while start >= 0:
        open_index = start + len(marker) - 1
        close = close_of(text, open_index)
        if close < 0:
            return text
        replacement = rewrite(text[open_index + 1:close])
        text = text[:start] + replacement + text[close + 1:]
        start = text.find(marker, start + len(replacement) if replacement else start)
    return text


def is_range_atom(bound: str) -> bool:
    """A bound that `..` binds correctly without parentheses: no operator outside the brackets of a call."""
    top_level, depth = "", 0
    for character in bound:
        depth += (character in "([") - (character in ")]")
        top_level += character if depth == 0 else ""
    return re.fullmatch(r"[\w.]*", top_level.replace("(", "").replace(")", "").replace("[", "").replace("]", "")) is not None


def substring_range(arguments: str) -> str:
    """Java `substring(begin[, end])` takes an end index where C# `Substring` takes a length: write a range instead."""
    parts = [part if is_range_atom(part) else f"({part})" for part in split_arguments(arguments)]
    if len(parts) == 1:
        return f"[{parts[0]}..]"
    if len(parts) == 2:
        return f"[{parts[0]}..{parts[1]}]"
    return f".Substring({arguments})"


def rewrite_concat(text: str) -> str:
    """`Stream.concat(a, b)` becomes `a.Concat(b)`: the two streams are the first operands of a LINQ chain."""
    marker = "Stream.concat("
    start = text.find(marker)
    while start >= 0:
        open_index = start + len(marker) - 1
        close = close_of(text, open_index)
        arguments = split_arguments(text[open_index + 1:close]) if close >= 0 else []
        if len(arguments) != 2:
            return text
        text = text[:start] + arguments[0] + ".Concat(" + arguments[1] + ")" + text[close + 1:]
        start = text.find(marker)
    return text


def split_arguments(arguments: str) -> list[str]:
    parts, depth, current = [], 0, ""
    for character in arguments:
        depth += {"(": 1, "[": 1, "<": 0, ")": -1, "]": -1}.get(character, 0)
        if character == "," and depth == 0:
            parts.append(current.strip())
            current = ""
        else:
            current += character
    return parts + [current.strip()] if current.strip() else parts


# ---------------------------------------------------------------------------------------------------------------
# Documentation comments
# ---------------------------------------------------------------------------------------------------------------

def xml_text(text: str) -> str:
    codes: list[str] = []

    def keep(kind):
        def inner(match):
            codes.append(f"<c>{escape(match.group(1))}</c>" if kind == "code" else f'<see cref="{cref(match.group(1))}"/>')
            return f"\x01{len(codes) - 1}\x01"
        return inner

    text = re.sub(r"\{@code\s+([^{}]*(?:\{[^{}]*\}[^{}]*)*)\}", keep("code"), text)
    text = re.sub(r"\{@(?:link|linkplain|value)\s+([^{}]*)\}", keep("link"), text)
    text = escape(re.sub(r"</?p>|<br\s*/?>", " ", text))
    return re.sub(r"\x01(\d+)\x01", lambda match: codes[int(match.group(1))], text).strip()


def escape(text: str) -> str:
    return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def cref(target: str) -> str:
    target = target.strip().split()[0].replace("#", "").replace("{", "{").strip()
    return pascal(target) if target.isupper() else target


def convert_javadoc(lines: list[str], indent: str) -> list[str]:
    body = [re.sub(r"\s?\*/\s*$", "", line) for line in lines]
    body = [re.sub(r"^/\*\*\s?", "", line) for line in body]
    body = [re.sub(r"^\*\s?", "", line).rstrip() for line in body]
    paragraph, params, summary = [], [], []
    for line in body:
        param = re.match(r"@param\s+(\w+)\s*(.*)", line)
        if param:
            params.append([param.group(1), param.group(2)])
        elif line.startswith("@") and not line.startswith("@code"):
            params.append(None)
        elif params and params[-1] is not None:
            params[-1][1] += " " + line
        elif not params:
            summary.append(line)
    text = xml_text(" ".join(part for part in summary if part))
    out = [f"{indent}/// <summary>{text}</summary>"] if text else []
    for param in params:
        if param:
            out.append(f'{indent}/// <param name="{param[0]}">{xml_text(param[1])}</param>')
    return out if len(out) > 1 or not text else out


def wrap_summary(lines: list[str]) -> list[str]:
    """Breaks a long one-line summary at 120 columns, as the hand-written files do."""
    out = []
    for line in lines:
        match = re.match(r"(\s*)/// <summary>(.*)</summary>$", line)
        if not match or len(line) <= 120:
            out.append(line)
            continue
        indent, words, current = match.group(1), match.group(2).split(), ""
        rows = []
        for word in words:
            if len(indent) + 4 + len(current) + len(word) > 116 and current:
                rows.append(current)
                current = ""
            current = (current + " " + word).strip()
        rows.append(current)
        out += [f"{indent}/// <summary>"] + [f"{indent}/// {row}" for row in rows] + [f"{indent}/// </summary>"]
    return out


# ---------------------------------------------------------------------------------------------------------------
# Pre-pass: what the file declares
# ---------------------------------------------------------------------------------------------------------------

def components_of(text: str) -> set[str]:
    names = set()
    for match in re.finditer(r"\brecord\s+\w+\s*(?:<[^>]*>)?\(([^)]*)\)", text):
        for component in split_arguments(match.group(1)):
            if component:
                names.add(component.split()[-1])
    for match in re.finditer(r"\b(\w+)\(\)\s*\{\s*return (?:this\.)?\1;\s*\}", text):
        names.add(match.group(1))
    return names


def constants_of(text: str) -> set[str]:
    names = {m.group(1) for m in re.finditer(r"static\s+final\s+[\w<>\[\], .?]+?\s+(\w+)\s*[=;]", text)}
    enum = re.search(r"\benum\s+\w+\s*(?:implements [\w, <>]+)?\{\s*([A-Z][A-Z0-9_]*(?:\([^;{}]*?\))?"
                     r"(?:\s*,\s*[A-Z][A-Z0-9_]*(?:\([^;{}]*?\))?)*)", text)
    if enum:
        names |= set(re.findall(r"(?:^|,)\s*([A-Z][A-Z0-9_]*)", re.sub(r"\([^()]*\)", "", enum.group(1))))
    return names


def methods_of_with_body(text: str) -> set[str]:
    """Zero-argument methods that are more than `return field;`: never turned into properties."""
    found = set(re.findall(r"^\s*" + MODIFIERS + TYPE + r"\s+([a-z]\w*)\(\)\s*\{\s*$", text, re.M))
    return {name for name in found if not re.search(rf"\b{name}\(\)\s*\{{\s*return (?:this\.)?{name};\s*\}}", text)}


def methods_of(text: str) -> set[str]:
    found = set(re.findall(r"^\s*" + MODIFIERS + r"(?:<[^>]+>\s+)?" + TYPE + r"\s+([a-z]\w*)\s*\([^)]*\)\s*(?:throws [\w, .]+)?\s*[{;]\s*$",
                           text, re.M))
    return {name for name in found if name not in KEYWORDS}


# ---------------------------------------------------------------------------------------------------------------
# Line translation
# ---------------------------------------------------------------------------------------------------------------

class Context:
    def __init__(self, accessors: set[str], constants: set[str], methods: set[str], junit: bool):
        self.accessors, self.constants, self.methods, self.junit = accessors, constants, methods, junit
        self.stack: list[dict] = []
        self.depth = 0
        self.skip: dict | None = None
        self.three = False

    @property
    def kind(self) -> str:
        return self.stack[-1]["kind"] if self.stack else ""

    @property
    def at_member(self) -> bool:
        return bool(self.stack) and self.depth == self.stack[-1]["depth"] + 1


def braces(code: str) -> int:
    code = re.sub(r"\x00\d+\x00", "", code)
    return code.count("{") - code.count("}")


def map_types(code: str) -> str:
    """Declaration types: Java names to C# names, `List<T>` to `IReadOnlyList<T>` (a literal `new ArrayList` stays mutable)."""
    for java, csharp in TYPES.items():
        code = re.sub(rf"(?<![.\w]){java}\b(?!\.)", csharp, code)
    if "new ArrayList" in code or "new HashMap" in code:
        return code
    for java, csharp in COLLECTIONS.items():
        code = re.sub(rf"(?<![.\w]){java}<", csharp + "<", code)
    return code


def convert_expression(code: str, context: Context) -> str:
    # Types and exceptions.
    code = re.sub(r"\bString\.valueOf\(([^()]*)\)", r'$"{\1}"', code)
    code = re.sub(r"\bString\.join\(", "string.Join(", code)
    code = re.sub(r"([\w.]+(?:\([^()]*\))?)\.equalsIgnoreCase\(([^()]*(?:\([^()]*\))?)\)",
                  r"string.Equals(\1, \2, StringComparison.OrdinalIgnoreCase)", code)
    for java, csharp in {**EXCEPTIONS, **TYPES}.items():
        code = re.sub(rf"(?<![.\w]){java}\b(?!\.)", csharp, code)
    code = re.sub(r"\bPattern\.compile\(", "new Regex(", code)
    code = re.sub(r"\binstanceof\b", "is", code)
    code = map_types(code)
    code = re.sub(r"\bfinal\s+", "", code)
    code = re.sub(r"\btransient\s+", "", code)
    code = re.sub(r"catch\s*\(([\w.]+)(?:\s*\|\s*[\w.]+)+\s+(\w+)\)", r"catch (\1 \2)", code)
    # Optional.
    code = re.sub(r"Optional<([^<>]+(?:<[^<>]*>)?)>", r"\1?", code)
    code = re.sub(r"\bOptional\.empty\(\)", "null", code)
    code = re.sub(r"\bOptional\.(?:of|ofNullable)\(([^()]*)\)", r"\1", code)
    code = rewrite_calls(code, "orElse", lambda arguments: f" ?? {arguments}")
    code = rewrite_calls(code, "orElseThrow",
                         lambda arguments: f" ?? throw {arguments.split('->', 1)[1].strip()}" if "->" in arguments else
                         " ?? throw new InvalidOperationException()")
    code = rewrite_calls(code, "isPresent", lambda _: " is not null")
    # Collections.
    code = re.sub(r"\bnew (?:ArrayList|HashSet|LinkedList)<[^()]*>\(\)", "[]", code)
    code = re.sub(r"\bnew HashMap<[^()]*>\(\)", "[]", code)
    code = re.sub(r"\bList\.of\(\)", "[]", code)
    code = re.sub(r"\bList\.of\(", "[", code) if "List.of(" in code and not code_has_unbalanced_list(code) else code
    code = rewrite_list_of(code)
    code = re.sub(r"\bList\.copyOf\(([^()]*)\)", r"[.. \1]", code)
    code = re.sub(r"\b(?:Set|Collection)\.copyOf\(([^()]*)\)", r"[.. \1]", code)
    code = re.sub(r"\bArrays\.stream\(([^()]*)\)", r"\1", code)
    code = re.sub(r"\bObjects\.requireNonNull\(([^(),]+)(?:,[^()]*)?\)", r"ArgumentNullException.ThrowIfNull(\1)", code)
    code = re.sub(r"\bObjects\.hash\(", "HashCode.Combine(", code)
    code = re.sub(r"\bObjects\.equals\(", "Equals(", code)
    code = re.sub(r"\.stream\(\)", "", code)
    code = rewrite_concat(code)
    code = re.sub(r"\.(?:toLowerCase|toUpperCase)\(Locale\.ROOT\)",
                  lambda m: ".ToLowerInvariant()" if "Lower" in m.group(0) else ".ToUpperInvariant()", code)
    code = code.replace("Locale.ROOT", "CultureInfo.InvariantCulture")
    code = rewrite_calls(code, "get", lambda arguments: f"[{arguments}]" if "," not in arguments and arguments else f".Get({arguments})")
    code = rewrite_calls(code, "charAt", lambda arguments: f"[{arguments}]")
    code = rewrite_calls(code, "substring", substring_range)
    code = rewrite_calls(code, "length", lambda arguments: ".Length" if not arguments else f".Length({arguments})")
    code = rewrite_calls(code, "size", lambda arguments: ".Count" if not arguments else f".Size({arguments})")
    code = re.sub(r"!\s*([\w.]+(?:\([^()]*\))?)\.isEmpty\(\)", r"\1.Count != 0", code)
    code = re.sub(r"([\w.]+(?:\([^()]*\))?)\.isEmpty\(\)", r"\1.Count == 0", code)
    code = re.sub(r"([\w.]+(?:\([^()]*\))?)\.isBlank\(\)", r"PlainText.IsBlank(\1)", code)
    code = re.sub(r"\.sorted\(\)", ".Order()", code)
    code = re.sub(r"\.count\(\)", ".Count()", code)
    code = re.sub(r"\.toArray\([\w\[\]:]*(?:::new)?\)", ".ToArray()", code)
    code = re.sub(r"\.(toList|distinct|findFirst)\(\)", lambda m: "." + RENAMES.get(m.group(1), pascal(m.group(1))) + "()", code)
    # Lambdas and method references.
    code = re.sub(r"(\b\w+|\([\w, ]*\))\s*->", r"\1 =>", code)
    code = re.sub(r"\b([A-Z]\w*)::new\b", r"x => new \1(x)", code)
    code = re.sub(r"\b([A-Za-z_]\w*)::(\w+)", lambda m: f"{m.group(1)}.{pascal(m.group(2))}", code)
    # Accessors, constants, methods.
    if context.kind == "record":  # a component read as a field (`origin.key()`) is its property in C#
        for name in sorted(context.accessors, key=len, reverse=True):
            code = re.sub(rf"(?<![.\w\x00]){name}(?=\.[A-Za-z])", pascal(name), code)
    for name in sorted(context.accessors, key=len, reverse=True):
        code = re.sub(rf"(?<![\w]){name}\(\)", pascal(name), code)
    for name in sorted(context.methods - context.accessors):
        code = re.sub(rf"(?<![.\w]){name}(?=\()", pascal(name), code)
    for name in sorted(context.constants, key=len, reverse=True):
        code = re.sub(rf"\b{name}\b", pascal(name), code)
    code = re.sub(r"\b([A-Z]\w*)\.([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)*)\b(?!\()", lambda m: f"{m.group(1)}.{pascal(m.group(2))}", code)
    code = re.sub(r"\.([a-z]\w*)\(", lambda m: "." + RENAMES.get(m.group(1), pascal(m.group(1))) + "(", code)
    code = re.sub(r"\bthrow new (\w+)\(", r"throw new \1(", code)
    code = re.sub(r"\bfor\s*\(([^:;()]+?)\s+(\w+)\s*:\s*(.+)\)\s*\{", r"foreach (\1 \2 in \3) {", code)
    if context.junit:
        code = convert_assertions(code)
    return code


def code_has_unbalanced_list(code: str) -> bool:
    return True  # List.of is rewritten by rewrite_list_of, which pairs the brackets


def rewrite_list_of(code: str) -> str:
    start = code.find("List.of(")
    while start >= 0:
        open_index = start + len("List.of")
        close = close_of(code, open_index)
        if close < 0:
            return code
        code = code[:start] + "[" + code[open_index + 1:close] + "]" + code[close + 1:]
        start = code.find("List.of(")
    return code


def convert_assertions(code: str) -> str:
    code = re.sub(r"\bassertThrows\(([\w.]+)\.class\s*,\s*", r"Assert.Throws<\1>(", code)
    code = re.sub(r"\bassert(Equals|True|False|Null|NotNull|Same|NotEquals)\(", lambda m: "Assert." + {
        "Equals": "Equal", "NotEquals": "NotEqual"}.get(m.group(1), m.group(1)) + "(", code)
    return code


def declaration(line: str, indent: str, context: Context, name_of_type: str) -> list[str] | None:
    """Translates a member declaration at member depth; None when the line is not one."""
    kind = context.kind
    in_interface = kind == "interface"
    no_visibility = "" if in_interface else "internal "
    # Constructors.
    match = re.match(rf"^({MODIFIERS})({re.escape(name_of_type)})\(([^)]*)\)\s*(?:throws [\w, .]+)?\s*\{{\s*$", line)
    if match and kind in ("class", "enum"):
        visibility = "public" if "public" in match.group(1) else "private" if "private" in match.group(1) else "internal"
        return [f"{indent}{visibility} {match.group(2)}({match.group(3)})", f"{indent}{{"]
    # Methods.
    match = re.match(rf"^({MODIFIERS})(<[^>]+>\s+)?({TYPE})\s+(\w+)\(([^)]*)\)\s*(?:throws [\w, .]+)?\s*([{{;])\s*$", line)
    if match and match.group(3) not in KEYWORDS:
        modifiers = match.group(1).split()
        visibility = next((m for m in modifiers if m in ("public", "protected", "private")), "")
        keep = [m for m in modifiers if m in ("static", "abstract")]
        if match.group(4) in ("equals", "hashCode", "toString") and kind != "interface":
            visibility, keep = "public", ["override"]
        head = " ".join(([] if in_interface else [visibility or "internal"]) + keep)
        generic = (match.group(2) or "").strip()
        method = {"equals": "Equals", "hashCode": "GetHashCode", "toString": "ToString"}.get(match.group(4), match.group(4)) + generic
        body = f"{head + ' ' if head else ''}{match.group(3)} {method}({match.group(5)})"
        suffix = ";" if match.group(6) == ";" else ""
        result = [f"{indent}{body}{suffix}"]
        return result + ([f"{indent}{{"] if not suffix else [])
    # Fields.
    match = re.match(rf"^({MODIFIERS})({TYPE})\s+(\w+)\s*(=.*|;)?$", line)
    if match and match.group(2) not in KEYWORDS and (match.group(4) or ";").strip() != "" and not in_interface:
        modifiers = match.group(1).split()
        visibility = next((m for m in modifiers if m in ("public", "protected", "private")), "internal")
        rest = (match.group(4) or ";")
        static, final = "static" in modifiers, "final" in modifiers
        name = pascal(match.group(3)) if static and final else match.group(3)
        constant = static and final and match.group(2) in ("string", "String", "int", "long", "char", "bool", "boolean", "double") and \
            rest.startswith("=") and LITERAL.fullmatch(rest[1:].strip().rstrip(";").strip()) is not None
        flags = "const" if constant else "static readonly" if static and final else "static" if static else "readonly" if final else ""
        return [f"{indent}{visibility} {flags + ' ' if flags else ''}{match.group(2)} {name} {rest}".replace(" ;", ";")
                .replace(f"{name} =", f"{name} =")]
    del no_visibility
    return None


TYPE_HEADER = re.compile(
    r"^(?P<mods>(?:(?:public|protected|private|static|final|abstract|sealed|non-sealed)\s+)*)"
    r"(?P<kind>class|interface|enum|record)\s+(?P<name>\w+)\s*(?P<generics><[^>]*>)?\s*(?P<components>\([^)]*\))?"
    r"\s*(?:extends\s+(?P<extends>[\w<>., ]+?))?\s*(?:implements\s+(?P<implements>[\w<>., ]+?))?\s*"
    r"(?:permits\s+(?P<permits>[\w, ]+?))?\s*(?P<open>\{)?\s*$")


def type_header(match: re.Match, indent: str, top: bool, context: Context, records: set[str]) -> list[str]:
    modifiers = match.group("mods").split()
    visibility = "public" if "public" in modifiers else "private" if "private" in modifiers else "internal"
    if not top and "public" not in modifiers and "private" not in modifiers:
        visibility = "public" if context.kind == "interface" else "internal"
    kind, name = match.group("kind"), match.group("name")
    out = []
    if "sealed" in modifiers and kind == "interface" or match.group("permits"):
        out.append(f"{indent}{TODO}sealed hierarchy (permits {match.group('permits') or 'n/a'}): C# has no sealed interface; "
                   "an arch test or a closed set of records replaces it")
    bases = []
    if match.group("extends"):
        bases.append(re.sub(r"\bRuntimeException\b", "Exception", EXCEPTIONS.get(match.group("extends").strip(), match.group("extends").strip())))
    if match.group("implements"):
        bases += [part.strip() for part in match.group("implements").split(",")]
    final = "final" in modifiers or kind == "record" or (kind == "enum" and False)
    sealed = "sealed " if kind in ("class", "record") and final else ""
    abstract = "abstract " if "abstract" in modifiers else ""
    static = "static " if "static" in modifiers and kind == "class" and False else ""
    keyword = "record" if kind == "record" else kind
    components = ""
    if match.group("components"):
        parts = []
        for component in split_arguments(match.group("components")[1:-1]):
            type_, _, field = component.rpartition(" ")
            parts.append(f"{map_types(type_)} {pascal(field)}")
            records.add(field)
        components = "(" + ", ".join(parts) + ")"
    header = f"{indent}{visibility} {abstract}{sealed}{keyword} {name}{match.group('generics') or ''}{components}"
    if bases:
        header += " : " + ", ".join(bases)
    out.append(header)
    return out


def enum_constants(line: str, indent: str) -> list[str] | None:
    if not re.match(r"^[A-Z][A-Z0-9_]*(?:\(.*?\))?(?:\s*,\s*[A-Z][A-Z0-9_]*(?:\(.*?\))?)*\s*[;,]?$", line):
        return None
    names = [pascal(name) for name in re.findall(r"(?:^|,)\s*([A-Z][A-Z0-9_]*)", re.sub(r"\([^()]*\)", "", line))]
    out = []
    if "(" in line:
        out.append(f"{indent}{TODO}constant arguments of the Java enum: {line.rstrip(';, ')}")
    return out + [f"{indent}{', '.join(names)}" + ("," if line.endswith(";") else "")]


def translate(lines: list[str], context: Context, records: set[str], package: str) -> list[str]:
    out: list[str] = []
    index = 0
    literals: list[str] = []
    in_javadoc = False
    doc: list[str] = []
    pending_blank = False
    while index < len(lines):
        raw = lines[index]
        index += 1
        stripped = raw.strip()
        indent = " " * (len(raw) - len(raw.lstrip()))
        indent = indent.replace("\t", "    ")
        indent = " " * ((len(indent) // 3) * 4 if context.three else len(indent))  # this code base indents Java by 3
        # Documentation comments.
        if stripped.startswith("/**") or in_javadoc:
            in_javadoc = True
            doc.append(stripped)
            if stripped.endswith("*/"):
                in_javadoc = False
                out += wrap_summary(convert_javadoc(doc, indent_for(context, indent)))
                doc = []
            continue
        if stripped.startswith("/*") or stripped.startswith("*"):
            out.append(indent_for(context, indent) + stripped)
            continue
        if not stripped:
            out.append("")
            continue
        if stripped.startswith("//"):
            out.append(indent_for(context, indent) + stripped)
            continue
        indent = indent_for(context, indent)
        if stripped.startswith("@"):
            annotation = convert_annotation(stripped)
            if annotation:
                out.append(indent + annotation)
            continue
        # Join a multi-line collection factory.
        while re.search(r"\b(?:List|Set)\.of\(", stripped) and stripped.count("(") > stripped.count(")") and index < len(lines):
            stripped += " " + lines[index].strip()
            index += 1
        # Join a multi-line record header.
        while re.search(r"\brecord\s+\w+\s*\([^)]*$", stripped) and index < len(lines):
            stripped += " " + lines[index].strip()
            index += 1
        # String literals out of the way.
        literals.clear()

        def keep(match):
            literals.append(match.group(0))
            return f"\x00{len(literals) - 1}\x00"
        code = re.sub(r'"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])\'', keep, stripped)
        marker = ""
        for pattern in re.finditer(r"Pattern\.compile\(\x00(\d+)\x00", code):
            literals[int(pattern.group(1))], unsafe = java_regex_literal(literals[int(pattern.group(1))])
            if unsafe:
                marker = "  // TODO(java2cs): Java regex semantics (\\S in a class)"
        code = re.sub(r"\s//.*$", lambda m: "  " + m.group(0).strip(), code) if "//" in code else code
        trailing = ""
        if "//" in code:
            code, _, comment = code.partition("//")
            code, trailing = code.rstrip(), "  //" + comment
        trailing += marker
        translated = translate_code(code, indent, context, records)
        text = [line for line in translated]
        text = [re.sub(r"\x00(\d+)\x00", lambda m: literals[int(m.group(1))], line) for line in text]
        text = [flag(line) for line in text]
        if trailing and text:
            text[-1] += trailing
        out += text
    return out


ASCII_SPACE = r" \\t\\n\\x0B\\f\\r"
ASCII_BOUNDARY = r"(?:(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])|(?<![A-Za-z0-9_])(?=[A-Za-z0-9_]))"
JAVA_END = r"(?=(?:\\r\\n|[\\n\\r\\u0085\\u2028\\u2029])?\\z)"


def java_regex_literal(literal: str) -> tuple[str, bool]:
    """Rewrites `\\s \\S \\b \\w \\d` and a trailing `$` of a Java regex literal (source text, quotes included) to the
    Java-exact ASCII forms: .NET reads them as Unicode. Returns the literal and whether a rewrite was unsafe (`\\S` in a class)."""
    body, unsafe, in_class, out, index = literal[1:-1], False, False, [], 0
    while index < len(body):
        char = body[index]
        if char == "\\" and body[index + 1:index + 2] == "\\" and index + 2 < len(body):
            escape, index = body[index + 2], index + 3
            if escape == "s":
                out.append(ASCII_SPACE if in_class else f"[{ASCII_SPACE}]")
            elif escape == "S":
                unsafe |= in_class
                out.append("\\\\S" if in_class else f"[^{ASCII_SPACE}]")
            elif escape == "w":
                out.append("a-zA-Z0-9_" if in_class else "[a-zA-Z0-9_]")
            elif escape == "d":
                out.append("0-9" if in_class else "[0-9]")
            elif escape == "b" and not in_class:
                out.append(ASCII_BOUNDARY)
            else:
                out.append("\\\\" + escape)
            continue
        if char == "\\":
            out.append(body[index:index + 2])
            index += 2
            continue
        in_class = (char == "[") or (in_class and char != "]")
        out.append(JAVA_END if char == "$" and not in_class and index == len(body) - 1 else char)
        index += 1
    return '"' + "".join(out) + '"', unsafe


def flag(line: str) -> str:
    """Marks, on the line itself, what the pass leaves in Java."""
    if TODO in line or line.lstrip().startswith("//"):
        return line
    if "new Regex(" in line:
        return line + f"  {TODO}Regex: matches() is a full match; prefer [GeneratedRegex] for Native AOT"
    leftover = [token for token in JAVA_ONLY if token in line]
    return line + f"  {TODO}{leftover[0].strip()}" if leftover else line


def indent_for(context: Context, source_indent: str) -> str:
    return source_indent


def convert_annotation(annotation: str) -> str:
    if annotation.startswith(("@Override", "@SuppressWarnings", "@FunctionalInterface", "@SafeVarargs", "@Nullable")):
        return ""
    simple = {"@Test": "[Fact]", "@ParameterizedTest": "[Theory]"}
    for name, attribute in simple.items():
        if annotation.startswith(name):
            return attribute
    return f"{TODO}annotation {annotation}"


def translate_code(code: str, indent: str, context: Context, records: set[str]) -> list[str]:
    before = context.depth
    delta = braces(code)
    top = not context.stack
    code_for_header = re.sub(r"^(?:@\w+(?:\([^)]*\))?\s+)+", "", code)
    out: list[str]
    header = TYPE_HEADER.match(code_for_header) if (top or context.at_member) else None
    skipped = context.skip is not None
    if header:
        kind = header.group("kind")
        out = type_header(header, indent, top, context, records)
        if kind == "record" and header.group("open") and False:
            pass
        opens = bool(header.group("open"))
        context.stack.append({"kind": kind, "depth": before, "name": header.group("name"), "enum_done": kind != "enum",
                              "components": records.copy()})
        if opens:
            out.append(f"{indent}{{")
        context.depth += delta
        return out
    if skipped and context.skip is not None and before >= context.skip["depth"] and context.skip["name"] != "compact":
        pass
    if context.skip is not None:
        body = convert_expression(code, context)
        context.depth += delta
        out = [f"{indent}// {body}"] if body.strip() not in ("{", "}") or context.depth > context.skip["depth"] else []
        if context.depth <= context.skip["depth"]:
            context.skip = None
        return out if body.strip() not in ("{",) else []
    top_kind = context.kind
    if context.at_member:
        # Record compact constructor.
        compact = re.match(rf"^({MODIFIERS})({re.escape(context.stack[-1]['name'])})\s*\{{\s*$", code)
        if compact and top_kind == "record":
            context.skip = {"depth": before, "name": "compact"}
            context.depth += delta
            return [f"{indent}{TODO}compact constructor: move its checks into the type or a factory (kept below as a comment)"]
        # Record members equals/hashCode/toString are generated: drop them.
        if top_kind == "record" and re.match(rf"^{MODIFIERS}(?:boolean equals|int hashCode|String toString)\(", code):
            context.skip = {"depth": before, "name": "generated"}
            context.depth += delta
            if delta == 0:
                context.skip = None
            return []
        # Enum constants first.
        enum_state = context.stack[-1]
        if top_kind == "enum" and not enum_state["enum_done"]:
            constants = enum_constants(code, indent)
            if constants:
                enum_state["enum_done"] = True
                context.depth += delta
                if code.rstrip().endswith(";") and re.search(r"\(.*\)", code) or code.rstrip().endswith(";"):
                    pass
                return constants + _enum_rest(context, enum_state, code)
        # Getter turned property is handled at text level (see getter_properties).
        members = declaration(code, indent, context, context.stack[-1]["name"])
        if members is not None:
            if top_kind == "enum" and enum_state["enum_done"] and context.skip is None and enum_state.get("rest"):
                pass
            members = [convert_expression_keep_declaration(line, context) for line in members]
            context.depth += delta
            return members
    body = convert_expression(code, context)
    body = re.sub(r"\bsuper\(", "base(", body)
    if body.startswith("throw new") is False and re.match(r"^(?:final )?\w+ \w+ = ", body) is None:
        pass
    context.depth += delta
    return [indent + part for part in allman(body)]


def allman(body: str) -> list[str]:
    """Java's `} else {` and `if (..) {` on the C# line layout of this code base: braces on their own line."""
    match = re.match(r"^(\}\s*)?(.*?)\s*\{$", body)
    if not match or body == "{" or not (match.group(1) or match.group(2)):
        return [body]
    lines = ["}"] if match.group(1) else []
    rest = match.group(2)
    if rest:
        lines.append(rest)
    return lines + ["{"]


def _enum_rest(context: Context, state: dict, code: str) -> list[str]:
    if not code.rstrip().endswith(";"):
        return []
    if context.depth > state["depth"] + 1:
        return []
    # What follows the constants (fields, constructor, methods) stays as a commented translation.
    context.skip = {"depth": state["depth"] + 1, "name": "enum-body", "enum": True}
    return [f"{' ' * 4}{TODO}the enum body below (fields, constructor, methods) has no C# enum counterpart; "
            "usually an extension class or a value record"]


def convert_expression_keep_declaration(line: str, context: Context) -> str:
    indent = line[:len(line) - len(line.lstrip())]
    return indent + convert_expression(line.strip(), context)


def getter_properties(text: str) -> str:
    """`public T x() { return x; }` -> `public T X => x;` (multi-line getters, before the line pass)."""
    pattern = re.compile(r"^(?P<indent>[ \t]*)(?P<mods>(?:public |protected |private |static |final )*)(?P<type>[\w.]+(?:<[^()]*?>)?(?:\[\])*)\s+"
                         r"(?P<name>\w+)\(\)\s*\{\s*\n\s*return (?:this\.)?(?P=name);\s*\n\s*\}[ \t]*$", re.M)

    def convert(match):
        mods = match.group("mods").replace("final ", "")
        return f"{match.group('indent')}{mods}{match.group('type')} {pascal(match.group('name'))} => {match.group('name')};"
    return pattern.sub(convert, text)


def finish(text: str) -> str:
    text = re.sub(r"(\b(?:record|enum) \w+(?:<[^>]*>)?(?:\([^)]*\))?(?: : [^\n{]+)?)\n\s*\{\s*\n\s*\}", r"\1;", text)
    text = re.sub(r"(public (?:sealed )?class \w+ : \w+)\n(\s*\{[^\n]*\n)((?:\s*///[^\n]*\n)*)", r"\1\n\2\3", text)
    text = re.sub(r"(\n[ ]*)((?:public|internal|private) [\w.<>\[\]?, ]*\w\([^)]*\))\n(\s*)\{\n\s*base\((.*)\);\n", r"\1\2 : base(\4)\n\3{\n", text)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.rstrip() + "\n"


def header_of(text: str) -> tuple[str, list[str], list[str], str]:
    package = re.search(r"^package\s+([\w.]+);", text, re.M)
    package_name = package.group(1) if package else ""
    usings: set[str] = set()
    notes: list[str] = []
    for match in re.finditer(r"^import\s+(static\s+)?([\w.]+?)(\.\*)?;", text, re.M):
        static, name, star = match.group(1), match.group(2), match.group(3)
        if static:
            continue
        owner = name if star else name.rsplit(".", 1)[0]
        if name in IMPLICIT_IMPORTS or owner in IMPLICIT_IMPORTS or name.startswith("org.junit") or name.startswith("org.opentest4j"):
            continue
        mapped = next((target for prefix, target in IMPORT_USINGS.items() if owner == prefix or name == prefix), None)
        if mapped:
            usings.add(mapped)
        elif owner.startswith("io.github.qa.foundry"):
            target = namespace_of(owner)
            if target != namespace_of(package_name):
                usings.add(target)
        else:
            notes.append(f"{TODO}unmapped import {name}{star or ''}")
    ordered = sorted(usings, key=lambda using: (not using.startswith("System"), using))
    return namespace_of(package_name) if package_name else "", ordered, notes, package_name


def convert(text: str, accessors: frozenset[str] | set[str] = frozenset()) -> str:
    text = text.replace("\r\n", "\n")
    namespace, usings, notes, _ = header_of(text)
    body = re.sub(r"^(?:package|import)\s[^\n]*\n", "", text, flags=re.M)
    junit = "org.junit" in text
    own_methods = methods_of_with_body(text)
    known = (set(accessors) - own_methods) | (components_of(text) - own_methods)
    body = getter_properties(body)
    body = re.sub(r"\n\s*\n\s*\n", "\n\n", body).lstrip("\n")
    context = Context(known, constants_of(text), methods_of(text) - known, junit)
    records: set[str] = set()
    context.three = re.search(r"^   \S", body, re.M) is not None
    lines = translate(body.split("\n"), context, records, namespace)
    result = "\n".join(lines)
    result = restore_record_components(result)
    head = [f"using {using};" for using in usings] + notes
    prefix = "\n".join(head) + ("\n\n" if head else "")
    prefix += f"namespace {namespace};\n\n" if namespace else ""
    return exception_suffix(finish(prefix + result))


EXCEPTION_CLASS = re.compile(r"^(?P<head>[ ]*(?:public |internal )?(?:sealed )?class )(?P<name>\w+)(?= : \w*Exception\b)", re.M)


def exception_suffix(text: str) -> str:
    """A Java exception named without the suffix (DictionaryNotFound extends RuntimeException) becomes
    DictionaryNotFoundException, as the ported code names them, and its reason code, super("DictionaryNotFound"), the
    constant Reason the entry points read."""
    match = EXCEPTION_CLASS.search(text)
    if not match or match.group("name").endswith("Exception"):
        return text
    name = match.group("name")
    text = re.sub(rf"\b(class|public|internal|private|protected) {name}\b(?=[ (])", rf"\1 {name}Exception", text)
    if f'base("{name}")' not in text:
        return text
    text = text.replace(f'base("{name}")', "base(Reason)")
    return re.sub(rf"(class {name}Exception[^\n]*\n([ ]*)\{{\n)",
                  lambda found: found.group(1) + f"{found.group(2)}    /// <summary>The reason code of the refusal.</summary>\n"
                  f'{found.group(2)}    public const string Reason = "{name}";\n\n', text, count=1)


def converted_name(path: Path, converted: str) -> str:
    """The file name of a converted class: an exception renamed with its suffix is written under its new name."""
    renamed = re.search(rf"\bclass ({re.escape(path.stem)}Exception)\b", converted)
    return (renamed.group(1) if renamed else path.stem) + ".cs"


def restore_record_components(text: str) -> str:
    return text


def declared_accessors(sources: list[str]) -> set[str]:
    names: set[str] = set()
    for source in sources:
        names |= components_of(source)
    return names


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description="First-pass Java to C# translation.")
    parser.add_argument("files", nargs="+", type=Path)
    parser.add_argument("-o", "--output", type=Path, help="directory receiving one .cs file per Java file")
    parser.add_argument("--accessors", default="", help="comma-separated record components / getters known from other files")
    arguments = parser.parse_args(argv)
    sources = {path: path.read_text(encoding="utf-8") for path in arguments.files}
    accessors = declared_accessors(list(sources.values())) | {name for name in arguments.accessors.split(",") if name}
    for path, text in sources.items():
        converted = convert(text, accessors)
        if arguments.output:
            arguments.output.mkdir(parents=True, exist_ok=True)
            (arguments.output / converted_name(path, converted)).write_text(converted, encoding="utf-8")
        else:
            sys.stdout.write(converted)
    todos = 0
    if arguments.output:
        todos = sum(file.read_text(encoding="utf-8").count(TODO) for file in arguments.output.glob("*.cs"))
        print(f"{len(sources)} file(s) written to {arguments.output}; {todos} TODO(java2cs) left for the second pass", file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
