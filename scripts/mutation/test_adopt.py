import argparse
import io
import json
import sys
import unittest
import zipfile
from contextlib import redirect_stdout
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import adopt  # noqa: E402

ORDER, PRICE = "src/Foundry.Domain/Order.cs", "src/Foundry.Domain/Price.cs"


def mutant(status, line=1):
    return {"status": status, "mutatorName": "Equality mutation", "replacement": "<",
            "location": {"start": {"line": line, "column": 1}, "end": {"line": line, "column": 5}}}


def report(files, source="as merged"):
    return {"files": {path: {"mutants": mutants, "source": source} for path, mutants in files.items()}, "testFiles": {}}


def adopted(main, commits):
    """commits: (files changed, reports of the pull request), the oldest first."""
    names = [f"commit-{number}" for number in range(len(commits))]
    history = dict(zip(names, commits))
    with redirect_stdout(io.StringIO()):
        return adopt.adopt(main, names, lambda name: history[name][0], lambda name: history[name][1], lambda commit, path: "as merged")["files"]


class AdoptTest(unittest.TestCase):
    def setUp(self):
        self.main = report({ORDER: [mutant("Killed")], PRICE: [mutant("Survived")]})

    def test_a_changed_file_takes_the_result_of_its_pull_request(self):
        files = adopted(self.main, [([ORDER], [report({ORDER: [mutant("Survived", 2)], PRICE: [mutant("Ignored")]})])])
        self.assertEqual([mutant("Survived", 2)], files[ORDER]["mutants"])
        self.assertEqual([mutant("Survived")], files[PRICE]["mutants"])

    def test_a_mutant_that_a_new_test_kills_takes_its_new_verdict(self):
        files = adopted(self.main, [(["tests/Foundry.UnitTest/PriceTest.cs"], [report({PRICE: [mutant("Killed")]})])])
        self.assertEqual([mutant("Killed")], files[PRICE]["mutants"])

    def test_the_last_of_two_pull_requests_on_a_file_wins(self):
        files = adopted(self.main, [([ORDER], [report({ORDER: [mutant("Survived", line)]})]) for line in (2, 3)])
        self.assertEqual([mutant("Survived", 3)], files[ORDER]["mutants"])

    def test_a_changed_file_without_result_leaves_the_report(self):
        self.assertEqual([PRICE], list(adopted(self.main, [([ORDER], [])])))

    def test_a_result_read_on_another_source_is_not_adopted(self):
        before_the_other_merge = report({ORDER: [mutant("Killed", 9)], PRICE: [mutant("Killed")]}, source="older")
        files = adopted(self.main, [([ORDER], [before_the_other_merge])])
        self.assertEqual({PRICE: [mutant("Survived")]}, {path: content["mutants"] for path, content in files.items()})

    def test_only_a_commit_and_a_repository_reach_the_commands(self):
        for pattern, text in ((adopt.COMMIT, "--output=/tmp/x"), (adopt.COMMIT, "main"), (r"[\w-]+/[\w.-]+", "a/b/../c")):
            with self.subTest(text), self.assertRaises(argparse.ArgumentTypeError):
                adopt.matching(pattern)(text)

    def test_a_commit_outside_the_measured_code_asks_for_no_report(self):
        def never(*_):
            raise AssertionError("no report to look for")
        self.assertEqual(self.main, adopt.adopt(self.main, ["commit"], lambda _: ["webui/src/App.tsx"], never, never))

    def test_reads_the_first_run_of_each_project_in_the_artifact(self):
        archive = io.BytesIO()
        with zipfile.ZipFile(archive, "w") as content:
            content.writestr("since/Foundry.Domain/reports/mutation-report.json", json.dumps(report({ORDER: []})))
            content.writestr("since/again-Foundry.Domain/reports/mutation-report.json", json.dumps(report({PRICE: []})))
            content.writestr("merged-report.json", json.dumps(report({PRICE: []})))
        self.assertEqual([report({ORDER: []})], adopt.reports_in(archive.getvalue()))


if __name__ == "__main__":
    unittest.main()
