"""Splits the complete run of mutation-api.yml into shards that run side by side, then combines their reports.

The API tests start a host for each test, so one mutant costs seconds, and one of the code every host starts with costs
a minute: the complete run takes far more than the 6 h GitHub gives a job. Each shard mutates its own source files of
Foundry.Api, shared out on each run by what Stryker mutates in them, so new code never lands in one shard only: when the
shards get slow, raise COUNT. Each file of the combined report comes from the shard that owns it, the other shards only list it as ignored.

    python3 scripts/mutation/shards.py names                        the shard names, as a JSON list (the job matrix)
    python3 scripts/mutation/shards.py mutate <name>                the --mutate options of a shard, one per line
    python3 scripts/mutation/shards.py combine --output <json> <name>=<report> ...
"""
import argparse
import json
import re
import sys
from pathlib import Path

from merge import relative
from paths import REPOSITORY, inside, repository_path

API = "src/Foundry.Api"
COUNT = 24
COMMENTS = re.compile(r"//.*|/\*[\s\S]*?\*/")
CONDITIONS = re.compile(r"[=!<>]=|&&|\|\||\?| [<>+\-*/%&|^] |<<|>>|!\w|\+\+|\+=|\b(?:true|false)\b")
STATEMENTS = re.compile(r'"[^"]*"|;')
NAMES = [f"api-{number}" for number in range(1, COUNT + 1)]


def weight(code):
    """About how many mutants Stryker makes of this code: a condition or a calculation gives several, a statement or a text one."""
    code = COMMENTS.sub("", code)
    return 20 + 3 * len(CONDITIONS.findall(code)) + len(STATEMENTS.findall(code))


def sources(root=REPOSITORY):
    """Path relative to the repository -> weight, for every source file of Foundry.Api."""
    found = {}
    for path in (Path(root) / API).rglob("*.cs"):
        inner = path.relative_to(root)
        if not {"bin", "obj"} & set(inner.parts):
            found[inner.as_posix()] = weight(path.read_text(encoding="utf-8-sig"))
    return found


def share(sizes):
    """Shard name -> its files: the heaviest file first, each to the lightest shard."""
    shards = {name: [] for name in NAMES}
    weights = dict.fromkeys(NAMES, 0)
    for path, size in sorted(sizes.items(), key=lambda file: (-file[1], file[0])):
        lightest = min(NAMES, key=weights.get)
        shards[lightest].append(path)
        weights[lightest] += size
    return shards


def mutate(files):
    return [f"**/{path}" for path in sorted(files)]


def combine(reports, shards):
    """reports: shard name -> JSON report; shards: shard name -> its files. Every file from its owner; test files united."""
    files, test_files, first = {}, {}, None
    for name, report in reports.items():
        first = first or report
        for path, content in report.get("files", {}).items():
            if relative(path) in shards[name]:
                files[relative(path)] = content
        test_files.update({relative(path): content for path, content in report.get("testFiles", {}).items()})
    combined = {key: value for key, value in (first or {}).items() if key not in ("files", "testFiles")}
    combined["files"] = dict(sorted(files.items()))
    combined["testFiles"] = dict(sorted(test_files.items()))
    return combined


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("names")
    commands.add_parser("mutate").add_argument("name", choices=NAMES)
    joined = commands.add_parser("combine")
    joined.add_argument("--output", required=True, type=repository_path)
    joined.add_argument("reports", nargs="+", help="<shard name>=<JSON report of that shard>")
    arguments = parser.parse_args(argv)
    if arguments.command == "names":
        print(json.dumps(NAMES))
    elif arguments.command == "mutate":
        print("\n".join(mutate(share(sources())[arguments.name])))
    else:
        paths = dict(pair.partition("=")[::2] for pair in arguments.reports)
        try:
            paths = {name: inside(path) for name, path in paths.items()}
        except ValueError as outside:
            parser.error(str(outside))
        unknown, missing = set(paths) - set(NAMES), set(NAMES) - set(paths)
        if unknown or missing:
            parser.error(f"unknown shards: {sorted(unknown)}, missing shards: {sorted(missing)}")
        reports = {}
        for name in NAMES:
            with open(inside(paths[name]), encoding="utf-8") as source:
                reports[name] = json.load(source)
        with open(inside(arguments.output), "w", encoding="utf-8") as target:
            json.dump(combine(reports, share(sources())), target)
    return 0


if __name__ == "__main__":
    sys.exit(main())
