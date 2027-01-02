"""Splits the tests of the complete run of mutation.yml into parts that run side by side, then combines their reports.

Stryker runs each test alone to capture its coverage, in a process whose memory grows with the number of tests: with all
of them, the capture alone reached the 6 h GitHub gives a job. So each job mutates one project against one part of
the tests, and a mutant is detected when one part detects it. When the jobs get slow, raise COUNT.

    python3 scripts/mutation/parts.py matrix                   the jobs: project and part, as JSON
    python3 scripts/mutation/parts.py config --part <n> --tests <list> --config <stryker config> --output <config>
                                                                    the Stryker configuration with a filter on the part
    python3 scripts/mutation/parts.py combine --output <json> <folder>
        the report of all jobs, from <folder>/mutation-part-<project>-<n>/mutation-report.json; fails when one is missing

<list> is what the test assembly prints with `-list full/json -preEnumerateTheories`.
"""
import argparse
import json
import os
import sys
from collections import Counter

from merge import files_of, identity, united
from paths import inside, repository_path

PROJECTS = ("Foundry.Domain", "Foundry.Application")
# With 8 and 15,300 tests, each of the two processes of a job reached its memory limit after about 500 tests: the test cut
# then counts as covering every mutant, and the job ran past its 350 min. 24 gives each process about 320 tests.
COUNT = 24
PARTS = range(1, COUNT + 1)
VERDICTS = ("Killed", "Timeout", "RuntimeError", "Survived", "NoCoverage")  # the first that a part gives wins


def share(tests):
    """Part -> its test classes. In the order of their names: the classes of a folder test the same code, and the fewer
    parts cover a mutant, the fewer times it runs."""
    sizes = Counter(test["Class"] for test in tests)
    parts, before = {part: [] for part in PARTS}, 0
    for name in sorted(sizes):
        middle = before + sizes[name] / 2
        parts[1 + int(middle * COUNT / len(tests))].append(name)
        before += sizes[name]
    return parts


def configuration(config, classes):
    only = "|".join(f"FullyQualifiedName~{name}." for name in classes)
    return {"stryker-config": dict(config["stryker-config"], **{"test-case-filter": only})}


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
    commands.add_parser("matrix")
    config = commands.add_parser("config")
    config.add_argument("--part", required=True, type=int, choices=PARTS)
    for option in ("--tests", "--config", "--output"):
        config.add_argument(option, required=True, type=repository_path)
    joined = commands.add_parser("combine")
    joined.add_argument("--output", required=True, type=repository_path)
    joined.add_argument("folder", type=repository_path)
    arguments = parser.parse_args(argv)
    if arguments.command == "matrix":
        print(json.dumps([{"project": project, "part": part} for project in PROJECTS for part in PARTS]))
    elif arguments.command == "config":
        tests = read(arguments.tests)
        classes = share(tests)[arguments.part]
        write(arguments.output, configuration(read(arguments.config), classes))
        held = sum(test["Class"] in set(classes) for test in tests)
        print(f"Part {arguments.part} of {COUNT}: {held} tests of {len(tests)}, in {len(classes)} classes.")
    else:
        paths = [os.path.join(arguments.folder, f"mutation-part-{project}-{part}", "mutation-report.json")
                 for project in PROJECTS for part in PARTS]
        write(arguments.output, combine([read(path) for path in paths]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
