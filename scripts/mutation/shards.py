"""Splits the complete run of mutation-api.yml into eight shards that run side by side, then combines their reports.

The API tests start a host for each test, so one mutant costs seconds: the complete run does not fit in the 2 h of one
job. Each shard mutates one part of Foundry.Domain + Foundry.Application (the parts do not overlap and cover all of it);
each file of the combined report comes from the shard that owns it, the other shards only list it as ignored.

    python3 scripts/mutation/shards.py names                        the shard names, as a JSON list (the job matrix)
    python3 scripts/mutation/shards.py mutate <name>                the --mutate options of a shard, one per line
    python3 scripts/mutation/shards.py combine --output <json> <name>=<report> ...
"""
import argparse
import json
import sys

from merge import relative

DOMAIN = "src/Foundry.Domain/"
APPLICATION = "src/Foundry.Application/"
DESIGN = DOMAIN + "Design/"
VALUE_OBJECTS = DESIGN + "ValueObjects/"
PROPOSAL = DOMAIN + "Proposal/"
CONTRACT = DOMAIN + "Contract/"
TEAM_CONTEXT = DOMAIN + "TeamContext/"
APPLICATION_PROPOSAL = APPLICATION + "Proposal/"

# name -> (what it mutates: (folder, None) for the whole folder, (folder, "A-L") for the files of the folder itself whose
# name starts with one of these capitals; folders inside them left to another shard). Sized on the mutants each part
# had to test in a complete run (about 500 each, about 5 s a mutant).
SHARDS = {
    "value-objects-a-l": ([(VALUE_OBJECTS, "A-L")], []),
    "value-objects-m-z": ([(VALUE_OBJECTS, "M-Z")], []),
    "design-other": ([(DESIGN, None)], [VALUE_OBJECTS]),
    "domain-proposal": ([(PROPOSAL, None)], []),
    "contract-and-team-context": ([(CONTRACT, None), (TEAM_CONTEXT, None)], []),
    "domain-other": ([(DOMAIN, None)], [DESIGN, PROPOSAL, CONTRACT, TEAM_CONTEXT]),
    "application-proposal": ([(APPLICATION_PROPOSAL, None)], []),
    "application-other": ([(APPLICATION, None)], [APPLICATION_PROPOSAL]),
}


def includes(path, folder, letters):
    if not path.startswith(folder):
        return False
    if letters is None:
        return True
    rest = path[len(folder):]
    first, last = letters.split("-")
    return "/" not in rest and first <= rest[:1] <= last


def owner(path):
    """The shard that mutates this file (a path relative to the repository), else None."""
    for name, (included, excluded) in SHARDS.items():
        if any(includes(path, folder, letters) for folder, letters in included) \
                and not any(path.startswith(folder) for folder in excluded):
            return name
    return None


def mutate(name):
    included, excluded = SHARDS[name]
    globs = [f"**/{folder}**/*.cs" if letters is None else f"**/{folder}[{letters}]*.cs" for folder, letters in included]
    return globs + [f"!**/{folder}**/*.cs" for folder in excluded]


def combine(reports):
    """reports: shard name -> JSON report. Every file from its owner; test files united."""
    files, test_files, first = {}, {}, None
    for name, report in reports.items():
        first = first or report
        for path, content in report.get("files", {}).items():
            if owner(relative(path)) == name:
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
    shard = commands.add_parser("mutate")
    shard.add_argument("name", choices=SHARDS)
    joined = commands.add_parser("combine")
    joined.add_argument("--output", required=True)
    joined.add_argument("reports", nargs="+", help="<shard name>=<JSON report of that shard>")
    arguments = parser.parse_args(argv)
    if arguments.command == "names":
        print(json.dumps(list(SHARDS)))
    elif arguments.command == "mutate":
        print("\n".join(mutate(arguments.name)))
    else:
        paths = dict(pair.partition("=")[::2] for pair in arguments.reports)
        unknown, missing = set(paths) - set(SHARDS), set(SHARDS) - set(paths)
        if unknown or missing:
            parser.error(f"unknown shards: {sorted(unknown)}, missing shards: {sorted(missing)}")
        reports = {}
        for name in SHARDS:
            with open(paths[name], encoding="utf-8") as source:
                reports[name] = json.load(source)
        with open(arguments.output, "w", encoding="utf-8") as target:
            json.dump(combine(reports), target)
    return 0


if __name__ == "__main__":
    sys.exit(main())
