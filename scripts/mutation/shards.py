"""Splits the complete run of mutation-api.yml into shards that run side by side, then combines their reports.

The API tests start a host for each test, so one mutant costs seconds: the complete run does not fit in the 2 h of one
job, nor in 5 h. Each shard mutates one part of Foundry.Api + Foundry.Infrastructure (the parts do not overlap and cover all of it);
each file of the combined report comes from the shard that owns it, the other shards only list it as ignored.

    python3 scripts/mutation/shards.py names                        the shard names, as a JSON list (the job matrix)
    python3 scripts/mutation/shards.py mutate <name>                the --mutate options of a shard, one per line
    python3 scripts/mutation/shards.py project <name>               the one project a shard mutates (Stryker's --project)
    python3 scripts/mutation/shards.py combine --output <json> <name>=<report> ...
"""
import argparse
import json
import sys

from merge import relative

API = "src/Foundry.Api/"
INFRA = "src/Foundry.Infrastructure/"


def infra(*folders):
    return [INFRA + folder + "/" for folder in folders]


# Infrastructure folders by shard. Each Infrastructure shard first pays the coverage capture of all the integration
# tests (about 1 h 40), then about 15 s a mutant: about 1 700 lines of C# (450 mutants) each keeps a shard under 4 h.
INFRASTRUCTURE = {
    "team-context": ["TeamContext"],
    "traffic": ["Traffic"],
    "design": ["Design"],
    "proposal": ["Proposal", "Proposals"],
    "ai": ["Ai"],
    "checks": ["Checks"],
    "contract-audits": ["ContractAudits"],
    "openapi": ["OpenApi"],
    "microcks": ["Microcks"],
    "contract-correction": ["ContractCorrection"],
    "forges": ["AzureDevOps", "GitHub"],
    "imports": ["HarImport", "Messages", "Forges", "JsonTrees"],
    "contracts-and-stores": ["ContractCompatibility", "FoundryInstances", "Stores", "Yaml"],
}
OWNED = [folder for folders in INFRASTRUCTURE.values() for folder in folders]

# name -> (folders it mutates, folders inside them left to another shard); infrastructure-other takes the other folders
# of Infrastructure and its root files.
SHARDS = {
    "api-traffic": ([API + "Traffic/"], []),
    "api-other": ([API], [API + "Traffic/"]),
    **{f"infrastructure-{name}": (infra(*folders), []) for name, folders in INFRASTRUCTURE.items()},
    "infrastructure-other": ([INFRA], infra(*OWNED)),
}


def owner(path):
    """The shard that mutates this file (a path relative to the repository), else None."""
    for name, (included, excluded) in SHARDS.items():
        if any(path.startswith(folder) for folder in included) \
                and not any(path.startswith(folder) for folder in excluded):
            return name
    return None


def mutate(name):
    included, excluded = SHARDS[name]
    globs = [f"**/{folder}**/*.cs" for folder in included]
    return globs + [f"!**/{folder}**/*.cs" for folder in excluded]


def project(name):
    """Each shard stays inside one project: Stryker captures the coverage of every test once per project it mutates."""
    included, _ = SHARDS[name]
    return "Foundry.Api" if all(folder.startswith(API) for folder in included) else "Foundry.Infrastructure"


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
    for command in ("mutate", "project"):
        commands.add_parser(command).add_argument("name", choices=SHARDS)
    joined = commands.add_parser("combine")
    joined.add_argument("--output", required=True)
    joined.add_argument("reports", nargs="+", help="<shard name>=<JSON report of that shard>")
    arguments = parser.parse_args(argv)
    if arguments.command == "names":
        print(json.dumps(list(SHARDS)))
    elif arguments.command == "mutate":
        print("\n".join(mutate(arguments.name)))
    elif arguments.command == "project":
        print(project(arguments.name))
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
