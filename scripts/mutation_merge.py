"""Builds the complete mutation report of a pull request from the last complete report of main and the --since run.

Stryker.NET 5.2.0 cannot do it (its --with-baseline gives no result back for the files left unchanged), so: a source
file the pull request changed, or whose mutants the --since run tested again (a changed test covers them), takes the
result of the pull request; every other file keeps the result of main; a file deleted by the pull request disappears.
File paths are made relative to the repository (from `src/` or `tests/`), so the two runs can come from different
folders. Test files are united: they only tell `mutation_summary.py` which killers are Gherkin scenarios.
"""
import argparse
import json
import sys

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


def retested(content):
    return any(mutant.get("status") in TESTED for mutant in content.get("mutants", []))


def merge(main, pull_requests, changed):
    changed = {relative(path) for path in changed}
    files = {path: content for path, content in files_of(main).items() if path not in changed}
    test_files = {relative(path): content for path, content in main.get("testFiles", {}).items()}
    for report in pull_requests:
        for path, content in files_of(report).items():
            if path in changed or retested(content):
                files[path] = content
        test_files.update({relative(path): content for path, content in report.get("testFiles", {}).items()})
    merged = {key: value for key, value in main.items() if key not in ("files", "testFiles")}
    merged["files"] = dict(sorted(files.items()))
    merged["testFiles"] = dict(sorted(test_files.items()))
    return merged


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--main", required=True, help="last complete JSON report of main")
    parser.add_argument("--changed", required=True, help="file listing the paths the pull request changed, one per line")
    parser.add_argument("--output", required=True)
    parser.add_argument("reports", nargs="+", help="JSON reports of the --since run")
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
