"""Gives the API tests a second chance on the mutants of Foundry.Domain + Foundry.Application that the unit run left alive.

The unit run (mutation.yml: unit tests + Gherkin) owns the score of Domain + Application. The API run (mutation-api.yml)
mutates Foundry.Api, and also tests again only the survivors of the unit run: a survivor that an API test
kills is "rescued", and `summary.py --rescued` counts it as detected in the score of the unit run.

    python3 scripts/mutation/rescue.py mutate --report <unit report> --changed <file> [--project <name>] [--part <n>/<parts>] [--root <repository>]
        the --mutate options of the survivors, one per line: each a span of characters around one mutant
        (`**/src/.../File.cs{start..end}`), so Stryker builds only those mutants (and any other inside the same span).
        --part 2/4: the second of four parts that run side by side, together every survivor.
    python3 scripts/mutation/rescue.py rescued --report <unit report> --changed <file> --output <json> [--before <json>] <API report> ...
        the survivors of the unit report that the API reports detected, as a JSON list of identities. --before, the list of
        the last run, keeps those that this run, limited to what changed, did not test again; --changed-since-before
        lists the paths changed since that run, whose entries no longer match the source. Without --report (no usable unit
        report), only that list is kept.

A survivor is kept only when its file is unchanged since the unit report (`--changed` lists the paths changed since
then, one per line): elsewhere its location no longer matches the source.
"""
import argparse
import json
import os
import sys

from merge import files_of, identity
from paths import inside, repository_path, under

DETECTED = {"Killed", "Timeout"}
UNDETECTED = {"Survived", "NoCoverage"}
CORE = ("src/Foundry.Domain/", "src/Foundry.Application/")
MARGIN = 2  # characters around the mutant: Stryker's span filter keeps the mutants inside the span


def survivors(report, changed):
    """Path -> undetected mutants of Domain + Application, in the files left unchanged since the report."""
    found = {}
    for path, content in files_of(report).items():
        if not path.startswith(CORE) or path in changed:
            continue
        mutants = [mutant for mutant in content.get("mutants", []) if mutant.get("status") in UNDETECTED]
        if mutants:
            found[path] = mutants
    return found


def offset(starts, position):
    """Character index of a 1-based line and column (as Stryker's JSON report gives them)."""
    line = min(max(position.get("line", 1), 1), len(starts))
    return starts[line - 1] + max(position.get("column", 1) - 1, 0)


def line_starts(text):
    starts = [0]
    for index, character in enumerate(text):
        if character == "\n":
            starts.append(index + 1)
    return starts


def mutate(report, changed, root, project=None):
    return spans(survivors(report, changed), root, project)


def spans(mutants_by_file, root, project=None):
    """The --mutate options that keep only these mutants: a span of characters around each."""
    patterns = []
    for path, mutants in sorted(mutants_by_file.items()):
        if project and not path.startswith(f"src/{project}/"):
            continue
        try:
            source = under(root, path)
        except ValueError:
            continue
        if not os.path.isfile(source):
            continue
        with open(source, encoding="utf-8-sig") as text:
            content = text.read()
        starts = line_starts(content)
        around = set()
        for mutant in mutants:
            location = mutant.get("location", {})
            start = max(offset(starts, location.get("start", {})) - MARGIN, 0)
            end = min(offset(starts, location.get("end", {})) + MARGIN, len(content))
            around.add((start, end))
        patterns += [f"**/{path}{{{start}..{end}}}" for start, end in sorted(around)]
    return patterns


def part_of(text):
    """An argparse type: `<n>/<parts>`, from 1/<parts> to <parts>/<parts>."""
    number, _, parts = text.partition("/")
    if not (number.isdecimal() and parts.isdecimal() and 1 <= int(number) <= int(parts)):
        raise argparse.ArgumentTypeError(f"{text} is not <n>/<parts>")
    return int(number), int(parts)


def slice_of(patterns, part):
    """The patterns of one part. A file stays whole, as its spans may overlap: each mutant is tested, and judged, once."""
    number, parts = part
    by_file = {}
    for pattern in patterns:
        by_file.setdefault(pattern.partition("{")[0], []).append(pattern)
    slices = [[] for _ in range(parts)]
    for _, spans in sorted(by_file.items(), key=lambda file: (-len(file[1]), file[0])):
        min(slices, key=len).extend(spans)
    return slices[number - 1]


def key(path, mutant):
    return [path, *identity(mutant)]


def rescued(report, changed, api_reports, before=()):
    wanted = {tuple(key(path, mutant)) for path, mutants in survivors(report, changed).items() for mutant in mutants}
    # A file changed since the unit report is not judged here: its entries wait for the next one.
    found = {entry for entry in map(tuple, before) if entry in wanted or entry[0] in changed}
    for api in api_reports:
        for path, content in files_of(api).items():
            for mutant in content.get("mutants", []):
                candidate = tuple(key(path, mutant))
                if mutant.get("status") in DETECTED and candidate in wanted:
                    found.add(candidate)
                elif mutant.get("status") in UNDETECTED:
                    found.discard(candidate)
    return [list(item) for item in sorted(found, key=lambda item: tuple("" if part is None else str(part) for part in item))]


def unchanged(before, changed_since_before):
    """The entries of the last list whose file did not change since: elsewhere their location no longer matches."""
    return [list(entry) for entry in before if entry[0] not in changed_since_before]


def read(path):
    with open(inside(path), encoding="utf-8") as source:
        return json.load(source)


def lines_of(path):
    if not path:
        return set()
    with open(inside(path), encoding="utf-8") as source:
        return {line.strip() for line in source if line.strip()}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    for name in ("mutate", "rescued"):
        command = commands.add_parser(name)
        command.add_argument("--report", required=name == "mutate", type=repository_path, help="JSON report of the unit run (memory branch, mutation/)")
        command.add_argument("--changed", required=name == "mutate", type=repository_path, help="paths changed since that report, one per line")
    commands.choices["mutate"].add_argument("--root", default=".", type=repository_path, help="the repository, to read the sources")
    commands.choices["mutate"].add_argument("--project", help="only the survivors of this project (Foundry.Domain…)")
    commands.choices["mutate"].add_argument("--part", type=part_of, default=(1, 1), help="<n>/<parts>: one part of these survivors")
    commands.choices["rescued"].add_argument("--output", required=True, type=repository_path)
    commands.choices["rescued"].add_argument("--before", type=repository_path, help="JSON list of the last run")
    commands.choices["rescued"].add_argument("--changed-since-before", type=repository_path, help="paths changed since the last run, one per line")
    commands.choices["rescued"].add_argument("reports", nargs="*", type=repository_path, help="JSON reports of the API run on the survivors")
    arguments = parser.parse_args(argv)
    report = read(arguments.report) if arguments.report else None
    changed = lines_of(arguments.changed)
    if arguments.command == "mutate":
        print("\n".join(slice_of(mutate(report, changed, arguments.root, arguments.project), arguments.part)))
        return 0
    before = unchanged(read(arguments.before) if arguments.before else [], lines_of(arguments.changed_since_before))
    found = rescued(report, changed, [read(path) for path in arguments.reports], before) if report else before
    with open(inside(arguments.output), "w", encoding="utf-8") as target:
        json.dump(found, target)
    print(f"Survivors of the unit run detected by the API tests: {len(found)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
