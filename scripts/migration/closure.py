#!/usr/bin/env python3
"""Java class closure of a step definition class (or any Java file): every domain and
application class it reaches by simple name, transitively, and which of them already
have a C# file of the same name under dotnet/src.

Usage: closure.py [--list] [--root .] File.java...
"""
import argparse
import pathlib
import re
import sys

SOURCES = ("foundry-domain/src/main/java", "foundry-application/src/main/java")
IDENT = re.compile(r"\b[A-Z][A-Za-z0-9]+\b")
# One pass, leftmost first: a text block, a string or a char literal hides the comment
# markers it holds ("//", "/*"), and a comment hides the quotes it holds.
LEXEME = re.compile(
    r'(?P<text>"""(?:\\.|[^\\])*?""")'
    r'|(?P<string>"(?:\\.|[^"\\\n])*")'
    r"|(?P<char>'(?:\\.|[^'\\\n])+')"
    r"|(?P<line>//[^\n]*)"
    r"|(?P<block>/\*.*?\*/)",
    re.S,
)


def index(root):
    """Simple class name -> every Java file of that name, in path order."""
    classes = {}
    for source in SOURCES:
        for path in sorted((root / source).rglob("*.java")):
            classes.setdefault(path.stem, []).append(path)
    return classes


def code(text):
    """The Java text with its literals emptied and its comments blanked."""
    return LEXEME.sub(lambda lexeme: " " if lexeme.group("line") or lexeme.group("block") else '""', text)


def names(path):
    return set(IDENT.findall(code(path.read_text(encoding="utf-8"))))


def closure(starts, classes):
    """The names reached; a name held by several files follows all of them."""
    seen, todo = set(), list(starts)
    while todo:
        path = todo.pop()
        for name in names(path):
            if name in classes and name not in seen:
                seen.add(name)
                todo.extend(classes[name])
    return seen


def ambiguous(reached, classes):
    """The names reached that more than one Java file holds."""
    return sorted(name for name in reached if len(classes[name]) > 1)


def ported(root):
    done = set()
    for path in (root / "dotnet/src").rglob("*.cs"):
        done.add(path.stem)
        done.add(path.stem.removesuffix("Exception"))
    return done


def context(path):
    parts = path.parts
    layer = "domain" if "foundry-domain" in parts else "application"
    package = parts[parts.index(layer) + 1] if layer in parts else "?"
    return f"{layer}.{package}"


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", nargs="+", type=pathlib.Path)
    parser.add_argument("--root", type=pathlib.Path, default=pathlib.Path("."))
    parser.add_argument("--list", action="store_true", help="list the classes left to port")
    args = parser.parse_args(argv)
    classes = index(args.root)
    reached = closure(args.files, classes)
    done = ported(args.root)
    tally = {}
    for name in reached:
        for path in classes[name]:
            key = context(path)
            total, left = tally.get(key, (0, 0))
            tally[key] = (total + 1, left + (name not in done))
    for key in sorted(tally):
        print(f"{key}\t{tally[key][0]}\t{tally[key][1]} left")
    for name in ambiguous(reached, classes):
        print(f"ambiguous\t{name}\t" + " ".join(context(path) for path in classes[name]))
    if args.list:
        for name in sorted(n for n in reached if n not in done):
            for path in classes[name]:
                print(f"  {context(path)}\t{name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
