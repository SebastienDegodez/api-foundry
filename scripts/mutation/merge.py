"""Builds the complete mutation report of a pull request from the last complete report of main and the --since run.

Stryker.NET 5.2.0 cannot do it (its --with-baseline gives no result back for the files left unchanged), so: a source
file the pull request changed takes the result of the pull request; in a file left unchanged, a mutant the --since run
tested again (a changed test covers it) replaces the mutant of main with the same mutator, replacement and location,
and the others keep the result of main; a file deleted by the pull request disappears. The report of main must be
the one of the pull request's base: scripts/mutation/adopt.py brings it there.
File paths are made relative to the repository (from `src/` or `tests/`), so the two runs can come from different
folders. Test files are united: they only tell `summary.py` which killers are Gherkin scenarios.
"""
import argparse
import json
import sys

from paths import repository_path

TESTED = {"Killed", "Timeout", "Survived", "NoCoverage"}


def relative(path):
    """`/home/runner/work/x/x/src/Foundry.Domain/A.cs` -> `src/Foundry.Domain/A.cs`; any other path stays as it is."""
    normalized = path.replace("\\", "/")
    for marker in ("/src/", "/tests/"):
        index = normalized.rfind(marker)
        if index >= 0:
            return normalized[index + 1:]
    return normalized


def files_of(report):
    return {relative(path): content for path, content in report.get("files", {}).items()}


def identity(mutant):
    location = mutant.get("location", {})
    start, end = location.get("start", {}), location.get("end", {})
    return (mutant.get("mutatorName"), mutant.get("replacement"),
            start.get("line"), start.get("column"), end.get("line"), end.get("column"))


def with_retested(base, content):
    """The file of main, each mutant tested again by the pull request taking its new result."""
    retested = {identity(mutant): mutant for mutant in content.get("mutants", []) if mutant.get("status") in TESTED}
    if not retested:
        return base
    mutants = [retested.pop(identity(mutant), mutant) for mutant in base.get("mutants", [])]
    return dict(base, mutants=mutants + list(retested.values()))


def united(*reports):
    """The test files of the reports, each with the tests of all: a run on some tests lists only these."""
    files = {}
    for report in reports:
        for path, content in report.get("testFiles", {}).items():
            tests = files.setdefault(relative(path), (content, {}))[1]
            tests.update({test["id"]: test for test in content.get("tests", [])})
    return {path: dict(content, tests=list(tests.values())) for path, (content, tests) in sorted(files.items())}


def merge(main, pull_requests, changed):
    changed = {relative(path) for path in changed}
    files = {path: content for path, content in files_of(main).items() if path not in changed}
    for report in pull_requests:
        for path, content in files_of(report).items():
            if path in changed:
                files[path] = content
            elif path in files:
                files[path] = with_retested(files[path], content)
    merged = {key: value for key, value in main.items() if key not in ("files", "testFiles")}
    merged["files"] = dict(sorted(files.items()))
    merged["testFiles"] = united(main, *pull_requests)
    return merged


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--main", required=True, type=repository_path, help="last complete JSON report of main")
    parser.add_argument("--changed", required=True, type=repository_path, help="file listing the paths the pull request changed, one per line")
    parser.add_argument("--output", required=True, type=repository_path)
    parser.add_argument("reports", nargs="*", type=repository_path, help="JSON reports of the --since run")
    arguments = parser.parse_args(argv)
    with open(arguments.main, encoding="utf-8") as source:
        base = json.load(source)
    pull_requests = []
    for path in arguments.reports:
        with open(path, encoding="utf-8") as source:
            pull_requests.append(json.load(source))
    with open(arguments.changed, encoding="utf-8") as source:
        changed = [line.strip() for line in source if line.strip()]
    with open(arguments.output, "w", encoding="utf-8") as target:
        json.dump(merge(base, pull_requests, changed), target)
    return 0


if __name__ == "__main__":
    sys.exit(main())
