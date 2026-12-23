"""Combines Stryker.NET JSON reports into one mutation score and the share killed by Gherkin scenarios.

Detected = Killed + Timeout; undetected = Survived + NoCoverage; other statuses (Ignored, CompileError…) are left out,
as Stryker does. A test counts as Gherkin when Reqnroll generated it: Stryker lists only the tests it finds in source
files, so a killer id missing from `testFiles` is a generated scenario test; a listed name containing "Feature." counts
too. Each undetected mutant is listed first (file, line, column, status, mutator, replacement), so the run's log is
enough to work on the survivors without its report artifact. Exit code 1 when the combined score is under the threshold, when no mutant was tested, or when a report lists no
test and covers no mutant: Stryker then mapped no test to the mutants (wrong Stryker version, see scripts/mutation/mutation.sh), so neither the
score nor the Gherkin share can be trusted.
With --changed (the paths changed, one per line), a run without mutant passes when they hold no file of Domain or
Application: a change of the unit tests alone may leave nothing to mutate.
With --rescued (the list scripts/mutation/rescue.py writes), an undetected mutant that the API tests killed counts as
detected, and the score line says how many.
"""
import argparse
import json
import sys
from pathlib import Path

from merge import identity, relative
from paths import REPOSITORY, inside, repository_path

DETECTED = {"Killed", "Timeout"}
UNDETECTED = {"Survived", "NoCoverage"}
MUTATED = ("src/Foundry.Domain/", "src/Foundry.Application/")


def source_tests(report):
    """Id -> name of the tests Stryker found in source files (Reqnroll's generated tests are not among them)."""
    names = {}
    for test_file in report.get("testFiles", {}).values():
        for test in test_file.get("tests", []):
            names[test["id"]] = test.get("name", "")
    return names


def is_mapped(report):
    """Whether Stryker mapped tests to the mutants. A run on generated scenarios alone lists none, but they cover mutants."""
    return bool(source_tests(report)) or any(mutant.get("coveredBy") for source in report.get("files", {}).values()
                                             for mutant in source.get("mutants", []))


def is_gherkin(test_id, listed):
    return test_id not in listed or "Feature." in listed[test_id]


def is_rescued(path, mutant, rescued):
    return mutant.get("status") in UNDETECTED and (relative(path), *identity(mutant)) in rescued


def summarise(reports, rescued=frozenset()):
    detected = undetected = by_gherkin = by_api = 0
    for report in reports:
        listed = source_tests(report)
        for path, source in report.get("files", {}).items():
            for mutant in source.get("mutants", []):
                status = mutant.get("status")
                if is_rescued(path, mutant, rescued):
                    detected += 1
                    by_api += 1
                elif status in DETECTED:
                    detected += 1
                    if any(is_gherkin(test_id, listed) for test_id in mutant.get("killedBy") or []):
                        by_gherkin += 1
                elif status in UNDETECTED:
                    undetected += 1
    return detected, undetected, by_gherkin, by_api


def undetected_mutants(reports, rescued=frozenset()):
    """One line per Survived or NoCoverage mutant, in file then line order, its path from src/ when it has one."""
    lines = []
    for report in reports:
        for path, source in sorted(report.get("files", {}).items()):
            shown = path[path.index("src/"):] if "src/" in path else path
            for mutant in source.get("mutants", []):
                if mutant.get("status") in UNDETECTED and not is_rescued(path, mutant, rescued):
                    start = mutant.get("location", {}).get("start", {})
                    lines.append((shown, start.get("line", 0), start.get("column", 0), mutant["status"],
                                  mutant.get("mutatorName", ""), mutant.get("replacement", "")))
    return [f"{path}:{line}:{column} {status} {mutator}: {replacement}" for path, line, column, status, mutator, replacement
            in sorted(lines, key=lambda row: row[:3])]


def leaves_the_mutated_projects_alone(changed):
    """Whether the paths listed in this file, at least one, are all outside the projects Stryker mutates."""
    with open(inside(changed), encoding="utf-8") as source:
        paths = [line.strip() for line in source if line.strip()]
    return bool(paths) and not any(path.startswith(MUTATED) for path in paths)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--threshold", type=float, default=90.0)
    parser.add_argument("--label", default="Domain + Application", help="what the reports mutate, printed with the score")
    parser.add_argument("--allow-empty", action="store_true", help="a run without mutant passes (--since run from the API tests)")
    parser.add_argument("--changed", type=repository_path, help="paths changed, one per line: a run without mutant passes when none is mutated")
    parser.add_argument("--rescued", type=repository_path, help="JSON list of the undetected mutants the API tests killed (rescue.py)")
    parser.add_argument("reports", nargs="*")
    arguments = parser.parse_args(argv)
    reports = []
    for path in arguments.reports:
        report_file = Path(path).resolve()
        if not report_file.is_relative_to(REPOSITORY):
            raise SystemExit(f"{path} is outside {REPOSITORY}")
        with report_file.open(encoding="utf-8") as source:
            reports.append(json.load(source))
    rescued = frozenset()
    if arguments.rescued:
        with open(arguments.rescued, encoding="utf-8") as source:
            rescued = frozenset(tuple(item) for item in json.load(source))
    may_be_empty = arguments.allow_empty or (arguments.changed and leaves_the_mutated_projects_alone(arguments.changed))
    if may_be_empty and not any(summarise(reports, rescued)[:2]):
        print("No mutant tested.")
        return 0
    unmapped = [path for path, report in zip(arguments.reports, reports) if any(summarise([report])[:2]) and not is_mapped(report)]
    if unmapped:
        print("Stryker listed no test in " + ", ".join(unmapped) + ": tests were not mapped to mutants, the run is not trustworthy.")
        return 1
    detected, undetected, by_gherkin, by_api = summarise(reports, rescued)
    tested = detected + undetected
    if tested == 0:
        print("No mutant tested: an empty run fails.")
        return 1
    survivors = undetected_mutants(reports, rescued)
    if survivors:
        print("Undetected mutants:")
        print("\n".join(survivors))
    score = 100.0 * detected / tested
    share = 100.0 * by_gherkin / detected if detected else 0.0
    rescue = f", {by_api} of them by the API tests" if arguments.rescued else ""
    print(f"{arguments.label}: {score:.1f} % ({detected}/{tested} mutants detected{rescue}), threshold {arguments.threshold:g} %")
    print(f"Killed by a Gherkin scenario: {share:.1f} % of detected mutants ({by_gherkin}/{detected})")
    return 0 if score >= arguments.threshold else 1


if __name__ == "__main__":
    sys.exit(main())
