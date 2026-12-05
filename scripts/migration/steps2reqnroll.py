#!/usr/bin/env python3
"""Generate Reqnroll [Binding] class skeletons from Cucumber Java step definition classes.

Each @Given/@When/@Then/@And/@But method of a Java class becomes a public C# method with the same step
expression (Cucumber expression or regular expression, kept as is) and a PascalCase name; its body throws
PendingStepException, so a ported step is visible until someone writes it.

Usage:
  steps2reqnroll.py --namespace Foundry.UnitTest.TeamSpace -o out/ TeamSpaceSteps.java [...]
  steps2reqnroll.py --namespace Foundry.UnitTest.TeamSpace TeamSpaceSteps.java   # prints to stdout

An existing output file is never overwritten (hand-written bodies live there) unless --force is given.

Standard library only.
"""
import argparse
import re
import sys
from pathlib import Path

KEYWORDS = ("Given", "When", "Then", "And", "But")
# Cucumber Java maps And/But to the keyword of the previous step: Reqnroll has no [And]; they bind as [Given],
# [When] or [Then] at the step text level, so And/But become [StepDefinition].
JAVA_TO_CSHARP_TYPES = {
    "String": "string", "int": "int", "Integer": "int", "long": "long", "Long": "long", "double": "double",
    "Double": "double", "float": "float", "Float": "float", "boolean": "bool", "Boolean": "bool", "short": "short",
    "Short": "short", "byte": "byte", "Byte": "byte", "BigDecimal": "decimal", "BigInteger": "System.Numerics.BigInteger",
    "DataTable": "Reqnroll.DataTable", "char": "char", "Character": "char",
}
CSHARP_KEYWORDS = {
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
    "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
    "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
    "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override",
    "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
    "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
    "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
}

ANNOTATION = re.compile(r'@(' + "|".join(KEYWORDS) + r')\s*\(\s*"((?:[^"\\]|\\.)*)"\s*\)')
METHOD = re.compile(r'\s*(?:public\s+)?(?:\w+(?:<[^>]*>)?)\s+(\w+)\s*\(([^)]*)\)')
CLASS = re.compile(r'\bclass\s+(\w+)')
COMMENT = re.compile(r'//[^\n]*|/\*.*?\*/', re.S)
JAVA_ESCAPES = {"n": "\n", "t": "\t", "r": "\r", "b": "\b", "f": "\f", '"': '"', "'": "'", "\\": "\\"}


class Step:
    def __init__(self, keyword, expression, method, parameters):
        self.keyword = keyword
        self.expression = expression
        self.method = method
        self.parameters = parameters


def unescape_java(literal):
    """Value of a Java string literal body (\\\\d becomes \\d, \\" becomes ")."""
    out, index = [], 0
    while index < len(literal):
        char = literal[index]
        if char != "\\":
            out.append(char)
            index += 1
            continue
        nxt = literal[index + 1]
        if nxt == "u":
            out.append(chr(int(literal[index + 2:index + 6], 16)))
            index += 6
            continue
        out.append(JAVA_ESCAPES.get(nxt, "\\" + nxt))
        index += 2
    return "".join(out)


def pascal_case(name):
    parts = [part for part in re.split(r"_+", name) if part]
    return "".join(part[0].upper() + part[1:] for part in parts)


def csharp_type(java_type):
    base = re.sub(r"<.*>", "", java_type).strip()
    return JAVA_TO_CSHARP_TYPES.get(base.split(".")[-1], "object /* " + java_type.strip() + " */")


def csharp_parameter_name(name):
    return "@" + name if name in CSHARP_KEYWORDS else name


def parse_parameters(raw):
    parameters = []
    for chunk in filter(None, (piece.strip() for piece in re.split(r",(?![^<]*>)", raw))):
        tokens = re.sub(r"\bfinal\b", "", chunk).split()
        parameters.append((csharp_type(" ".join(tokens[:-1])), csharp_parameter_name(tokens[-1])))
    return parameters


def parse_steps(source):
    """The class name and the steps of one Java step definition class."""
    code = COMMENT.sub(lambda match: " " * len(match.group(0)) if "\n" not in match.group(0)
                       else "\n" * match.group(0).count("\n"), source)
    class_match = CLASS.search(code)
    if not class_match:
        raise ValueError("no class found")
    steps, seen, stacked = [], {}, []
    for annotation in ANNOTATION.finditer(code):
        stacked.append(annotation)
        method = METHOD.match(code, annotation.end())
        if not method:
            # Another step annotation on the same method (a Java `@Given` + `@When`): the method follows the last one.
            if not code[annotation.end():].lstrip().startswith("@"):
                raise ValueError("no method after " + annotation.group(0))
            continue
        name = pascal_case(method.group(1))
        seen[name] = seen.get(name, 0) + 1
        unique = name if seen[name] == 1 else name + str(seen[name])
        for each in stacked:
            steps.append(Step(each.group(1), unescape_java(each.group(2)), unique, parse_parameters(method.group(2))))
        stacked = []
    return class_match.group(1), steps


CUCUMBER_PARAMETERS = {"int": r"(-?\d+)", "float": r"(-?\d+(?:\.\d+)?)", "word": r"(\S+)", "string": r'"([^"]*)"', "": r"(.*)"}
CUCUMBER_SYNTAX = re.compile(r"\{\w*\}|\\.|\([^()\\]*\)")


def regex_escape(text):
    return re.sub(r"[.^$*+?()\[\]{}|\\]", lambda match: "\\" + match.group(0), text)


def reqnroll_expression(expression):
    """A Cucumber expression with parameters (`{}`, `{word}`, `{int}`), optional text (`lecture(s)`) or escapes (`\\/`) as the anchored regular
    expression Reqnroll reads (it knows no cucumber parameter types); regular expressions and plain texts are kept."""
    if expression.startswith("^") or expression.endswith("$") or not CUCUMBER_SYNTAX.search(expression):
        return expression
    out, index = [], 0
    for token in CUCUMBER_SYNTAX.finditer(expression):
        out.append(regex_escape(expression[index:token.start()]))
        text = token.group(0)
        out.append(regex_escape(text[1]) if text.startswith("\\")
                   else "(?:" + regex_escape(text[1:-1]) + ")?" if text.startswith("(")
                   else CUCUMBER_PARAMETERS.get(text[1:-1], r"(.*)"))
        index = token.end()
    out.append(regex_escape(expression[index:]))
    return "^" + "".join(out) + "$"


def csharp_literal(text):
    return '@"' + text.replace('"', '""') + '"'


def render(class_name, steps, namespace):
    lines = ["// <auto-generated skeleton by scripts/migration/steps2reqnroll.py from " + class_name + ".java>",
             "using System.Diagnostics.CodeAnalysis;", "using Reqnroll;", "", "namespace " + namespace + ";", "",
             "[Binding]",
             '[SuppressMessage("Performance", "CA1822", Justification = "Pending skeleton: bodies come with the port")]',
             "public sealed class " + class_name, "{"]
    methods = []
    for step in steps:
        if methods and methods[-1][0].method == step.method:
            methods[-1].append(step)
        else:
            methods.append([step])
    for position, group in enumerate(methods):
        step = group[0]
        parameters = ", ".join(kind + " " + name for kind, name in step.parameters)
        for each in group:
            attribute = "StepDefinition" if each.keyword in ("And", "But") else each.keyword
            lines.append("    [" + attribute + "(" + csharp_literal(reqnroll_expression(each.expression)) + ")]")
        lines += ["    public void " + step.method + "(" + parameters + ")", "    {",
                  "        throw new PendingStepException();", "    }"]
        if position < len(methods) - 1:
            lines.append("")
    lines.append("}")
    return "\n".join(lines) + "\n"


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("java_files", nargs="+", type=Path)
    parser.add_argument("--namespace", required=True, help="C# namespace of the generated classes")
    parser.add_argument("-o", "--output-dir", type=Path, help="write <Class>.cs here instead of stdout")
    parser.add_argument("--force", action="store_true", help="overwrite an existing output file")
    args = parser.parse_args(argv)
    generated = []
    for java_file in args.java_files:
        class_name, steps = parse_steps(java_file.read_text(encoding="utf-8"))
        generated.append((class_name, render(class_name, steps, args.namespace)))
    if args.output_dir is None:
        for _, code in generated:
            sys.stdout.write(code)
        return 0
    existing = [args.output_dir / (name + ".cs") for name, _ in generated if (args.output_dir / (name + ".cs")).exists()]
    if existing and not args.force:
        sys.stderr.write("refusing to overwrite " + ", ".join(str(path) for path in existing) + " (use --force)\n")
        return 1
    args.output_dir.mkdir(parents=True, exist_ok=True)
    for name, code in generated:
        (args.output_dir / (name + ".cs")).write_text(code, encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.exit(main())
