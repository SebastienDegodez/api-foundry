"""Combines Stryker.NET JSON reports into one mutation score and the share killed by Gherkin scenarios.

Detected = Killed + Timeout; undetected = Survived + NoCoverage; other statuses (Ignored, CompileError…) are left out,
as Stryker does. A test counts as Gherkin when Reqnroll generated it: Stryker lists only the tests it finds in source
files, so a killer id missing from `testFiles` is a generated scenario test; a listed name containing "Feature." counts
too. Each undetected mutant is listed first (file, line, column, status, mutator, replacement), so the run's log is
enough to work on the survivors without its report artifact. Exit code 1 when the combined score is under the threshold, when no mutant was tested, or when a report lists no
test at all: Stryker then mapped no test to the mutants (wrong Stryker version, see scripts/mutation/mutation.sh), so neither the
score nor the Gherkin share can be trusted.
"""
import argparse
import json
import sys

DETECTED = {"Killed", "Timeout"}
UNDETECTED = {"Survived", "NoCoverage"}


def source_tests(report):
    """Id -> name of the tests Stryker found in source files (Reqnroll's generated tests are not among them)."""
    names = {}
    for test_file in report.get("testFiles", {}).values():
        for test in test_file.get("tests", []):
            names[test["id"]] = test.get("name", "")
    return names


def is_gherkin(test_id, listed):
    return test_id not in listed or "Feature." in listed[test_id]


def summarise(reports):
    detected = undetected = by_gherkin = 0
    for report in reports:
        listed = source_tests(report)
        for source in report.get("files", {}).values():
            for mutant in source.get("mutants", []):
                status = mutant.get("status")
                if status in DETECTED:
                    detected += 1
                    if any(is_gherkin(test_id, listed) for test_id in mutant.get("killedBy") or []):
                        by_gherkin += 1
                elif status in UNDETECTED:
                    undetected += 1
    return detected, undetected, by_gherkin


def undetected_mutants(reports):
    """One line per Survived or NoCoverage mutant, in file then line order, its path from src/ when it has one."""
    lines = []
    for report in reports:
        for path, source in sorted(report.get("files", {}).items()):
            shown = path[path.index("src/"):] if "src/" in path else path
            for mutant in source.get("mutants", []):
                if mutant.get("status") in UNDETECTED:
                    start = mutant.get("location", {}).get("start", {})
                    lines.append((shown, start.get("line", 0), start.get("column", 0), mutant["status"],
                                  mutant.get("mutatorName", ""), mutant.get("replacement", "")))
    return [f"{path}:{line}:{column} {status} {mutator}: {replacement}" for path, line, column, status, mutator, replacement
            in sorted(lines, key=lambda row: row[:3])]


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--threshold", type=float, default=90.0)
    parser.add_argument("--label", default="Domain + Application", help="what the reports mutate, printed with the score")
    parser.add_argument("reports", nargs="*")
    arguments = parser.parse_args(argv)
    reports = [json.load(open(path, encoding="utf-8")) for path in arguments.reports]
    unmapped = [path for path, report in zip(arguments.reports, reports) if not source_tests(report)]
    if unmapped:
        print("Stryker listed no test in " + ", ".join(unmapped) + ": tests were not mapped to mutants, the run is not trustworthy.")
        return 1
    detected, undetected, by_gherkin = summarise(reports)
    tested = detected + undetected
    if tested == 0:
        print("No mutant tested: an empty run fails.")
        return 1
    survivors = undetected_mutants(reports)
    if survivors:
        print("Undetected mutants:")
        print("\n".join(survivors))
    score = 100.0 * detected / tested
    share = 100.0 * by_gherkin / detected if detected else 0.0
    print(f"{arguments.label}: {score:.1f} % ({detected}/{tested} mutants detected), threshold {arguments.threshold:g} %")
    print(f"Killed by a Gherkin scenario: {share:.1f} % of detected mutants ({by_gherkin}/{detected})")
    return 0 if score >= arguments.threshold else 1


if __name__ == "__main__":
    sys.exit(main())
