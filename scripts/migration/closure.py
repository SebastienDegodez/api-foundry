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
COMMENT = re.compile(r"//[^\n]*|/\*.*?\*/", re.S)
STRING = re.compile(r'"(?:\\.|[^"\\])*"')


def index(root):
    classes = {}
    for source in SOURCES:
        for path in (root / source).rglob("*.java"):
            classes.setdefault(path.stem, path)
    return classes


def names(path):
    text = path.read_text(encoding="utf-8")
    text = STRING.sub('""', COMMENT.sub("", text))
    return set(IDENT.findall(text))


def closure(starts, classes):
    seen, todo = set(), list(starts)
    while todo:
        path = todo.pop()
        for name in names(path):
            if name in classes and name not in seen:
                seen.add(name)
                todo.append(classes[name])
    return seen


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
        key = context(classes[name])
        total, left = tally.get(key, (0, 0))
        tally[key] = (total + 1, left + (name not in done))
    for key in sorted(tally):
        print(f"{key}\t{tally[key][0]}\t{tally[key][1]} left")
    if args.list:
        for name in sorted(n for n in reached if n not in done):
            print(f"  {context(classes[name])}\t{name}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
