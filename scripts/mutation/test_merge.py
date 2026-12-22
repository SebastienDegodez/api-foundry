import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import merge as mutation_merge  # noqa: E402
from paths import REPOSITORY  # noqa: E402

MAIN_ROOT = "/home/runner/work/api-foundry/api-foundry/"
PR_ROOT = "/home/runner/work/checkout/"


def mutants(*statuses):
    return {"mutants": [mutant(index, status) for index, status in enumerate(statuses)]}


def mutant(line, status):
    location = {"start": {"line": line, "column": 1}, "end": {"line": line, "column": 9}}
    return {"mutatorName": "Equality", "replacement": "!=", "location": location, "status": status}


class MutationMergeTest(unittest.TestCase):
    def setUp(self):
        self.main = {
            "schemaVersion": "2",
            "files": {
                MAIN_ROOT + "src/Foundry.Domain/Changed.cs": mutants("Survived"),
                MAIN_ROOT + "src/Foundry.Domain/Kept.cs": mutants("Killed", "Killed"),
                MAIN_ROOT + "src/Foundry.Domain/Covered.cs": mutants("Survived", "Survived"),
                MAIN_ROOT + "src/Foundry.Application/Deleted.cs": mutants("Killed"),
            },
            "testFiles": {MAIN_ROOT + "tests/Foundry.UnitTest/ATests.cs": {"tests": [{"id": "1", "name": "A"}]}},
        }
        self.pull_request = {
            "files": {
                PR_ROOT + "src/Foundry.Domain/Changed.cs": mutants("Killed"),
                PR_ROOT + "src/Foundry.Domain/Kept.cs": mutants("Ignored", "Ignored"),
                PR_ROOT + "src/Foundry.Domain/Covered.cs": mutants("Killed", "Ignored"),
            },
            "testFiles": {PR_ROOT + "tests/Foundry.UnitTest/BTests.cs": {"tests": [{"id": "2", "name": "B"}]}},
        }
        self.changed = ["src/Foundry.Domain/Changed.cs", "src/Foundry.Application/Deleted.cs"]

    def test_a_changed_file_takes_the_pull_request_and_an_unchanged_one_keeps_main(self):
        files = mutation_merge.merge(self.main, [self.pull_request], self.changed)["files"]
        self.assertEqual(mutants("Killed"), files["src/Foundry.Domain/Changed.cs"])
        self.assertEqual(mutants("Killed", "Killed"), files["src/Foundry.Domain/Kept.cs"])

    def test_in_an_unchanged_file_only_the_mutants_tested_again_take_the_pull_request(self):
        files = mutation_merge.merge(self.main, [self.pull_request], self.changed)["files"]
        self.assertEqual(mutants("Killed", "Survived"), files["src/Foundry.Domain/Covered.cs"])

    def test_a_deleted_file_disappears(self):
        files = mutation_merge.merge(self.main, [self.pull_request], self.changed)["files"]
        self.assertNotIn("src/Foundry.Application/Deleted.cs", files)

    def test_test_files_are_united_and_the_rest_of_main_kept(self):
        merged = mutation_merge.merge(self.main, [self.pull_request], self.changed)
        self.assertEqual(
            ["tests/Foundry.UnitTest/ATests.cs", "tests/Foundry.UnitTest/BTests.cs"], list(merged["testFiles"])
        )
        self.assertEqual("2", merged["schemaVersion"])

    def test_a_run_on_some_tests_takes_none_from_the_list_of_main(self):
        self.pull_request["testFiles"] = {PR_ROOT + "tests/Foundry.UnitTest/ATests.cs": {"tests": [{"id": "3", "name": "C"}]}}

        merged = mutation_merge.merge(self.main, [self.pull_request], self.changed)

        self.assertEqual(["1", "3"], [test["id"] for test in merged["testFiles"]["tests/Foundry.UnitTest/ATests.cs"]["tests"]])

    def test_without_any_run_the_report_of_main_stays(self):
        self.assertEqual(["src/Foundry.Domain/Covered.cs", "src/Foundry.Domain/Kept.cs"],
                         list(mutation_merge.merge(self.main, [], self.changed)["files"]))

    def test_main_writes_the_merged_report(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            folder = Path(folder)
            (folder / "main.json").write_text(json.dumps(self.main))
            (folder / "pr.json").write_text(json.dumps(self.pull_request))
            (folder / "changed.txt").write_text("\n".join(self.changed) + "\n")
            arguments = ["--main", str(folder / "main.json"), "--changed", str(folder / "changed.txt"),
                         "--output", str(folder / "merged.json"), str(folder / "pr.json")]
            self.assertEqual(0, mutation_merge.main(arguments))
            self.assertEqual(3, len(json.loads((folder / "merged.json").read_text())["files"]))


if __name__ == "__main__":
    unittest.main()
