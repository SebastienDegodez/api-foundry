#!/usr/bin/env python3
"""Checks the walkthrough guides against the page: each **bold** name must be a label of the page, in the language of the
guide, and the English and French guides must name the same labels in the same order and have the same steps.

The scripts take the page's decisions through the API when they run alone (AUTO=1), so they do not see a renamed button."""

import re
import sys
from pathlib import Path

SAMPLE = Path(__file__).resolve().parent
MESSAGES = SAMPLE.parent.parent / "src" / "Foundry.Infrastructure" / "Resources" / "i18n"


def labels(file_name):
    """The keys of each text of the page: {text: {key, ...}}."""
    keys_by_text = {}
    for line in (MESSAGES / file_name).read_text(encoding="utf-8").splitlines():
        key, separator, text = line.partition("=")
        if separator and key.startswith("ui."):
            keys_by_text.setdefault(text.replace("''", "'"), set()).add(key)
    return keys_by_text


def read(guide):
    text = guide.read_text(encoding="utf-8")
    prose = re.sub(r"^```.*?^```$", "", text, flags=re.MULTILINE | re.DOTALL)
    return re.findall(r"\*\*([^*]+)\*\*", prose), re.findall(r"^## (\d+)\.", prose, flags=re.MULTILINE)


def check(folder, english, french):
    problems = []
    names, steps = read(folder / "README.md")
    french_names, french_steps = read(folder / "README.fr.md")
    script_steps = re.findall(r"^step$", (folder / "play.sh").read_text(encoding="utf-8"), flags=re.MULTILINE)
    if steps != french_steps or len(steps) != len(script_steps):
        problems.append(f"steps differ: {len(steps)} in English, {len(french_steps)} in French, {len(script_steps)} in play.sh")
    problems += [f"not a label of the page in English: {name}" for name in names if name not in english]
    problems += [f"not a label of the page in French: {name}" for name in french_names if name not in french]
    if len(names) != len(french_names):
        problems.append(f"{len(names)} labels in English, {len(french_names)} in French")
    elif not problems:
        problems += [
            f"not the same label: {name} / {french_name}"
            for name, french_name in zip(names, french_names)
            if english[name].isdisjoint(french[french_name])
        ]
    return [f"{folder.relative_to(SAMPLE)}: {problem}" for problem in problems]


def main():
    english, french = labels("messages.properties"), labels("messages_fr.properties")
    folders = sorted(script.parent for script in SAMPLE.glob("walkthroughs/*/*/play.sh"))
    problems = [problem for folder in folders for problem in check(folder, english, french)]
    print("\n".join(problems) or f"{len(folders)} walkthroughs: every label is in the page, in English and in French")
    return 1 if problems or not folders else 0


if __name__ == "__main__":
    sys.exit(main())
