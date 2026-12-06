#!/usr/bin/env python3
"""Moves the Gherkin features from the Java tree into the .NET test project (git mv), where Foundry.UnitTest.csproj
linked them, and rewrites the csproj so that Reqnroll picks them up in place. Features no .NET binding links yet go to
dotnet/features-to-port/<folder>/, outside the test project, until the story that ports them moves them in.
Usage: scripts/migration/move_features.py [--apply]"""
import re, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "dotnet/tests/Foundry.UnitTest"
CSPROJ = PROJECT / "Foundry.UnitTest.csproj"
JAVA = "foundry-application/src/test/resources/feature/"
LINK = re.compile(r'<ReqnrollFeatureFiles Include="(?:\.\./){3}(?P<src>[^"]+)"\s+Link="(?P<link>[^"]+)"\s*/>')
COPY = re.compile(r'<None Include="(?:\.\./){3}(?P<src>[^"]+)"\s+Link="(?P<link>[^"]+)"')


def main(apply: bool) -> None:
    text = CSPROJ.read_text(encoding="utf-8")
    moves = {m["src"]: m["link"] for m in LINK.finditer(text)}
    linked = set(moves)
    for src in subprocess.run(["git", "ls-files", JAVA + "*.feature"], cwd=ROOT, capture_output=True, text=True,
                              check=True).stdout.split():
        if src not in linked:
            moves[src] = "../../features-to-port/" + src[len(JAVA):]
    for src, link in sorted(moves.items()):
        target = (PROJECT / link).resolve().relative_to(ROOT)
        print(f"git mv {src} {target}")
        if apply:
            (ROOT / target).parent.mkdir(parents=True, exist_ok=True)
            subprocess.run(["git", "mv", src, str(target)], cwd=ROOT, check=True)
    text = LINK.sub("", text)
    text = COPY.sub(lambda m: f'<None Include="{moves[m["src"]]}" Link="{m["link"]}"' if m["src"] in moves else m[0], text)
    text = re.sub(r"\n\s*<!--[^>]*-->\s*\n\s*<ItemGroup>\s*</ItemGroup>", "", text)
    text = re.sub(r"\n\s*<ItemGroup>\s*</ItemGroup>", "", text)
    text = re.sub(r"\n[ \t]*\n(?:[ \t]*\n)+", "\n\n", text)
    text = re.sub(r"(?m)^[ \t]+$\n", "", text)
    if apply:
        CSPROJ.write_text(text, encoding="utf-8")
    else:
        print(text)


if __name__ == "__main__":
    main("--apply" in sys.argv)
