"""Splits the complete run of mutation.yml by bounded context, in parts that run side by side, then combines their reports.

A part mutates one bounded context, its use cases (Foundry.Application) and its model (Foundry.Domain) together, against
the tests that cover it in the report of main. Stryker runs each test alone to capture its coverage, in a
process whose memory grows with the number of tests: a context that many tests cover is split again, by its tests. The
tests written since the last complete run, of which the report knows only what their pull request changed, and those that
cover neither project run against every mutant, in parts of their own. A mutant is detected when one part detects it. An
older test that reaches another context since can only leave a mutant alive there by mistake: a run by hand without the
report (every_test) tells.

    python3 scripts/mutation/parts.py plan --main <report> --last <plan of the last complete run> --tests <list> --output <plan>
        writes the parts with their tests, and prints the jobs as JSON. Without both, every test
        runs against every mutant
    python3 scripts/mutation/parts.py config --plan <plan> --part <id> --project <name> --config <stryker config> --output <config>
        the Stryker configuration of a part for one project; exit 4 when none of its tests covers the project
    python3 scripts/mutation/parts.py combine --output <json> <report> ...
    python3 scripts/mutation/parts.py combine --output <json> --plan <plan> --folder <folder>
        one report from several, given or from <folder>/mutation-part-<id>/mutation-report.json; fails when one is missing

<list> is what the test assembly prints with `-list full/json -preEnumerateTheories`.
"""
import argparse
import json
import math
import os
import re
import sys
from collections import Counter

from merge import files_of, identity, united
from paths import inside, repository_path
from useful_tests import configuration, method, recognised, tests_of

PROJECTS = ("Foundry.Domain", "Foundry.Application")
# Folder of Foundry.Domain or Foundry.Application -> its context in docs/architecture/context-map.md.
CONTEXTS = {
    "Access": "Access",
    "Catalogue": "Catalogue",
    "ClientGeneration": "Client generation",
    "Contract": "Contract governance",
    "ContractAudits": "Contract governance",
    "ContractScores": "Contract scores",
    "Design": "Test design",
    "ImportedApis": "Imported APIs",
    "PipelineGeneration": "Pipeline generation",
    "Proposal": "Proposal and decision",
    "Shared": "Shared kernel",
    "SharedKernel": "Shared kernel",
    "TeamContext": "Team context",
    "TeamSpace": "Team context",
    "Traffic": "Traffic observation",
}
EVERY_CONTEXT = "Every context, tests not placed yet"
# The two processes of a job each run half of its tests, and reach their memory limit after about 500: the test cut then
# counts as covering every mutant, and the job ran past its 350 min.
TESTS = 640
NOTHING_TO_RUN = 4
VERDICTS = ("Killed", "Timeout", "RuntimeError", "Survived", "NoCoverage")  # the first that a part gives wins


def place(path):
    """The project and the context of a source file, or None at the root of its project."""
    folders = path.split("/")
    return (folders[1], CONTEXTS.get(folders[2], folders[2])) if len(folders) > 3 else None


def covering(main, tests):
    """Context -> project -> the ids of the tests of the build that cover it in the report of main."""
    build, contexts = {test["ID"] for test in tests}, {}
    for path, content in files_of(main).items():
        if place(path):
            project, context = place(path)
            held = contexts.setdefault(context, {}).setdefault(project, set())
            held.update(*(covered | killers for covered, killers in map(tests_of, content.get("mutants", []))))
            held &= build
    return contexts


def share(sizes):
    """The methods in parts of about TESTS tests. In the order of their names: the tests of a folder test the same code,
    and the fewer parts cover a mutant, the fewer times it runs."""
    total = sum(sizes.values())
    count = max(1, math.ceil(total / TESTS))
    parts, before = [[] for _ in range(count)], 0
    for name in sorted(sizes):
        parts[int((before + sizes[name] / 2) * count / total)].append(name)
        before += sizes[name]
    return [part for part in parts if part]


def parts_of(context, projects, sizes):
    """The parts of a context; projects: project -> the methods that cover it."""
    shares = share({name: sizes[name] for name in set().union(*projects.values())})
    return [{
        "id": f"{re.sub('[^a-z]+', '-', context.lower())}-{number}",
        "name": f"{context} {number}/{len(shares)}" if len(shares) > 1 else context,
        "context": context,
        "tests": {project: sorted(set(names) & covering_it) for project, covering_it in sorted(projects.items())},
    } for number, names in enumerate(shares, 1)]


def methods_of(parts):
    return {name for part in parts for names in part["tests"].values() for name in names}


def plan(main, tests, last):
    """The parts of the run; last: those of the last complete run, whose tests alone are known to cover no other context."""
    sizes, named = Counter(map(method, tests)), {test["ID"]: method(test) for test in tests}
    before = methods_of(last)
    known = covering(main, [test for test in tests if method(test) in before]) if recognised(main, tests) else {}
    contexts = {context: {project: {named[test] for test in ids} for project, ids in projects.items()}
                for context, projects in known.items()}
    placed = set().union(*(names for projects in contexts.values() for names in projects.values()))
    parts = [part for context in sorted(contexts) for part in parts_of(context, contexts[context], sizes)]
    others = set(sizes) - placed or {min(sizes)}  # one at least: only this part sees a context that no test covers
    return parts + parts_of(EVERY_CONTEXT, {project: others for project in PROJECTS}, sizes)


def folders_of(context, project):
    """The --mutate options of a context. None for the tests of every context: they run against the whole project."""
    if context == EVERY_CONTEXT:
        return []
    folders = sorted(folder for folder, name in CONTEXTS.items() if name == context) or [context]
    return [f"**/src/{project}/{folder}/**/*.cs" for folder in folders]


def rank(mutant):
    status = mutant.get("status")
    return VERDICTS.index(status) if status in VERDICTS else len(VERDICTS)


def verdict(mutants):
    """One mutant from its results in each part: the strongest verdict, with the tests of every part."""
    result = dict(min(mutants, key=rank))
    for tests in ("coveredBy", "killedBy"):
        ids = sorted({test for mutant in mutants for test in mutant.get(tests) or []})
        if ids:
            result[tests] = ids
    return result


def combine(reports):
    files, results = {}, {}
    for report in reports:
        for path, content in files_of(report).items():
            files.setdefault(path, content)
            for mutant in content.get("mutants", []):
                results.setdefault(path, {}).setdefault(identity(mutant), []).append(mutant)
    combined = {key: value for key, value in reports[0].items() if key not in ("files", "testFiles")}
    combined["files"] = {path: dict(files[path], mutants=[verdict(mutants) for mutants in results.get(path, {}).values()])
                         for path in sorted(files)}
    combined["testFiles"] = united(*reports)
    return combined


def read(path):
    with open(inside(path), encoding="utf-8") as source:
        return json.load(source)


def write(path, content):
    with open(inside(path), "w", encoding="utf-8") as target:
        json.dump(content, target)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    planned = commands.add_parser("plan")
    for option in ("--main", "--last", "--tests", "--output"):
        planned.add_argument(option, required=True, type=repository_path)
    config = commands.add_parser("config")
    config.add_argument("--part", required=True)
    config.add_argument("--project", required=True, choices=PROJECTS)
    for option in ("--plan", "--config", "--output"):
        config.add_argument(option, required=True, type=repository_path)
    joined = commands.add_parser("combine")
    joined.add_argument("--output", required=True, type=repository_path)
    joined.add_argument("--plan", type=repository_path)
    joined.add_argument("--folder", type=repository_path)
    joined.add_argument("reports", nargs="*", type=repository_path)
    arguments = parser.parse_args(argv)
    if arguments.command == "plan":
        main_report, last = (read(path) if os.path.exists(path) else {} for path in (arguments.main, arguments.last))
        parts = plan(main_report, read(arguments.tests), last)
        write(arguments.output, parts)
        print(json.dumps([{"id": part["id"], "name": part["name"]} for part in parts]))
    elif arguments.command == "config":
        part = next(part for part in read(arguments.plan) if part["id"] == arguments.part)
        names = part["tests"].get(arguments.project)
        print(f"{part['name']}, {arguments.project}: {len(names or [])} tests, a theory counting for one.")
        if not names:
            return NOTHING_TO_RUN
        write(arguments.output, configuration(read(arguments.config), names, folders_of(part["context"], arguments.project)))
    else:
        planned = read(arguments.plan) if arguments.plan else []
        paths = [os.path.join(arguments.folder, f"mutation-part-{part['id']}", "mutation-report.json") for part in planned]
        write(arguments.output, combine([read(path) for path in paths + arguments.reports]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
