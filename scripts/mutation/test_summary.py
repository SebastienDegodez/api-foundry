import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import summary as mutation_summary  # noqa: E402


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
        self.assertEqual((4, 1, 2), mutation_summary.summarise([domain, application]))

    def test_fails_under_the_threshold_and_on_an_empty_run(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "r.json"
            unit = [("1", "UseCaseTest.Works")]
            path.write_text(json.dumps(report([{"status": "Survived"}], unit)))
            self.assertEqual(1, mutation_summary.main(["--threshold", "90", str(path)]))
            path.write_text(json.dumps(report([{"status": "Ignored"}], unit)))
            self.assertEqual(1, mutation_summary.main([str(path)]))
            path.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"]}], unit)))
            self.assertEqual(0, mutation_summary.main([str(path)]))

    def test_refuses_a_run_where_stryker_mapped_no_test(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "r.json"
            path.write_text(json.dumps(report([{"status": "Killed", "killedBy": ["1"]}], [])))
            self.assertEqual(1, mutation_summary.main([str(path)]))


if __name__ == "__main__":
    unittest.main()
