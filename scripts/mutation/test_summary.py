import contextlib
import io
import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import summary as mutation_summary  # noqa: E402
from paths import REPOSITORY  # noqa: E402


def report(mutants, tests):
    return {
        "files": {"A.cs": {"mutants": mutants}},
        "testFiles": {"T.cs": {"tests": [{"id": i, "name": n} for i, n in tests]}},
    }


class MutationSummaryTest(unittest.TestCase):
    def test_combines_reports_and_counts_gherkin_kills(self):
        domain = report(
            [{"status": "Killed", "killedBy": ["1"]}, {"status": "Survived"}, {"status": "Ignored"}],
            [("1", "Foundry.UnitTest.TeamSpace.TeamSpaceFeature.S1_Something")],
        )
        application = report(
            [{"status": "Killed", "killedBy": ["2"]}, {"status": "Timeout"}, {"status": "Killed", "killedBy": ["generated"]}],
            [("2", "UseCaseTest.Works")],
        )
        self.assertEqual((4, 1, 2, 0), mutation_summary.summarise([domain, application]))

    def test_lists_the_undetected_mutants_by_file_and_line(self):
        def mutant(status, line, mutator, replacement):
            return {"status": status, "mutatorName": mutator, "replacement": replacement,
                    "location": {"start": {"line": line, "column": 9}}}

        domain = {
            "files": {"/home/runner/work/api-foundry/api-foundry/src/Foundry.Domain/B.cs": {"mutants": [
                mutant("NoCoverage", 12, "Boolean mutation", "false"),
                mutant("Killed", 3, "Equality mutation", "!="),
                mutant("Survived", 4, "Equality mutation", "<"),
            ]}},
        }
        self.assertEqual(
            ["src/Foundry.Domain/B.cs:4:9 Survived Equality mutation: <",
             "src/Foundry.Domain/B.cs:12:9 NoCoverage Boolean mutation: false"],
            mutation_summary.undetected_mutants([domain]),
        )

    def test_fails_under_the_threshold_and_on_an_empty_run(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path = Path(folder) / "r.json"
            unit = [("1", "UseCaseTest.Works")]
            path.write_text(json.dumps(report([{"status": "Survived"}], unit)))
            self.assertEqual(1, mutation_summary.main(["--threshold", "90", str(path)]))
            path.write_text(json.dumps(report([{"status": "Ignored"}], unit)))
            self.assertEqual(1, mutation_summary.main([str(path)]))
            path.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"]}], unit)))
            self.assertEqual(0, mutation_summary.main([str(path)]))

    def test_a_survivor_the_api_tests_killed_counts_as_detected(self):
        survivor = {"status": "Survived", "mutatorName": "Equality mutation", "replacement": "<",
                    "location": {"start": {"line": 4, "column": 9}, "end": {"line": 4, "column": 11}}}
        other = dict(survivor, replacement=">")
        domain = {"files": {"/runner/src/Foundry.Domain/B.cs": {"mutants": [survivor, other]}},
                  "testFiles": {"T.cs": {"tests": [{"id": "1", "name": "UseCaseTest.Works"}]}}}
        rescued = frozenset({("src/Foundry.Domain/B.cs", "Equality mutation", "<", 4, 9, 4, 11)})

        self.assertEqual((1, 1, 0, 1), mutation_summary.summarise([domain], rescued))
        self.assertEqual(["src/Foundry.Domain/B.cs:4:9 Survived Equality mutation: >"],
                         mutation_summary.undetected_mutants([domain], rescued))
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            report_path, rescued_path = Path(folder) / "r.json", Path(folder) / "rescued.json"
            report_path.write_text(json.dumps(domain))
            rescued_path.write_text(json.dumps([list(item) for item in rescued]))
            self.assertEqual(0, mutation_summary.main(["--threshold", "50", "--rescued", str(rescued_path), str(report_path)]))

    def test_refuses_a_report_outside_the_repository(self):
        with self.assertRaises(SystemExit), contextlib.redirect_stderr(io.StringIO()):
            mutation_summary.main(["/etc/passwd"])

    def test_accepts_a_run_without_mutant_only_when_asked(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path = Path(folder) / "r.json"
            path.write_text(json.dumps(report([{"status": "Ignored"}], [{"id": "1", "name": "UseCaseTest.Works"}])))
            self.assertEqual(1, mutation_summary.main([str(path)]))
            self.assertEqual(0, mutation_summary.main(["--allow-empty", str(path)]))

    def test_accepts_a_run_without_mutant_only_when_no_mutated_project_changed(self):
        cases = (
            (["tests/Foundry.UnitTest/ATest.cs", "src/Foundry.Infrastructure/B.cs"], 0),
            (["tests/Foundry.UnitTest/ATest.cs", "src/Foundry.Domain/B.cs"], 1),
            (["src/Foundry.Application/C.cs"], 1),
            ([], 1),
        )
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path, changed = Path(folder) / "r.json", Path(folder) / "changed.txt"
            path.write_text(json.dumps(report([{"status": "Ignored"}], [("1", "UseCaseTest.Works")])))
            for files, expected in cases:
                with self.subTest(files=files):
                    changed.write_text("".join(f"{file}\n" for file in files))
                    self.assertEqual(expected, mutation_summary.main(["--changed", str(changed), str(path)]))

    def test_a_survivor_fails_even_when_no_mutated_project_changed(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path, changed = Path(folder) / "r.json", Path(folder) / "changed.txt"
            changed.write_text("tests/Foundry.UnitTest/ATest.cs\n")
            path.write_text(json.dumps(report([{"status": "Survived"}], [("1", "UseCaseTest.Works")])))
            self.assertEqual(1, mutation_summary.main(["--changed", str(changed), str(path)]))

    def test_refuses_a_run_where_stryker_mapped_no_test(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path = Path(folder) / "r.json"
            path.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"]}], [])))
            self.assertEqual(1, mutation_summary.main([str(path)]))

    def test_accepts_a_run_on_generated_scenarios_alone(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path = Path(folder) / "r.json"
            path.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"], "coveredBy": ["1"]}], [])))
            self.assertEqual(0, mutation_summary.main([str(path)]))

    def test_accepts_beside_another_a_report_that_tested_nothing(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            tested, idle = Path(folder) / "tested.json", Path(folder) / "idle.json"
            tested.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"]}], [{"id": "1", "name": "UseCaseTest.Works"}])))
            idle.write_text(json.dumps(report([{"status": "Ignored"}], [])))
            self.assertEqual(0, mutation_summary.main([str(tested), str(idle)]))

    def test_accepts_an_empty_run_that_lists_no_test_when_asked(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            path = Path(folder) / "r.json"
            path.write_text(json.dumps(report([{"status": "Ignored"}], [])))
            self.assertEqual(0, mutation_summary.main(["--allow-empty", str(path)]))


if __name__ == "__main__":
    unittest.main()
