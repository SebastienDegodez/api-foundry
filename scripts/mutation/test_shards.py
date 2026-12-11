import json
import subprocess
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import shards  # noqa: E402

ROOT = "/home/runner/work/api-foundry/api-foundry/"
SOURCES = [
    "src/Foundry.Domain/Design/ValueObjects/Shape.cs",
    "src/Foundry.Domain/Design/ValueObjects/Lifecycle.cs",
    "src/Foundry.Domain/Design/Services/Draws.cs",
    "src/Foundry.Domain/Design/IDraws.cs",
    "src/Foundry.Domain/Proposal/Proposal.cs",
    "src/Foundry.Domain/Contract/Contract.cs",
    "src/Foundry.Domain/Marker.cs",
    "src/Foundry.Application/Proposal/OpenPullRequest/OpenPullRequestUseCase.cs",
    "src/Foundry.Application/Design/GenerateExamples/GenerateExamplesUseCase.cs",
]


def report(statuses_by_file):
    return {
        "schemaVersion": "2",
        "files": {ROOT + path: {"mutants": [{"status": status}]} for path, status in statuses_by_file.items()},
        "testFiles": {},
    }


class ShardsTest(unittest.TestCase):
    def test_every_source_of_domain_and_application_has_one_shard(self):
        self.assertEqual(
            ["value-objects-m-z", "value-objects-a-l", "design-other", "design-other", "domain-proposal",
             "contract-and-team-context", "domain-other", "application-proposal", "application-other"],
            [shards.owner(path) for path in SOURCES])

    def test_a_file_outside_domain_and_application_has_no_shard(self):
        self.assertIsNone(shards.owner("src/Foundry.Api/Program.cs"))

    def test_the_mutate_options_exclude_what_another_shard_owns(self):
        self.assertEqual(
            ["**/src/Foundry.Domain/**/*.cs", "!**/src/Foundry.Domain/Design/**/*.cs", "!**/src/Foundry.Domain/Proposal/**/*.cs",
             "!**/src/Foundry.Domain/Contract/**/*.cs", "!**/src/Foundry.Domain/TeamContext/**/*.cs"],
            shards.mutate("domain-other"))

    def test_a_letter_range_mutates_the_files_of_the_folder_itself_by_their_first_capital(self):
        self.assertEqual(["**/src/Foundry.Domain/Design/ValueObjects/[A-L]*.cs"], shards.mutate("value-objects-a-l"))
        self.assertEqual("value-objects-a-l", shards.owner("src/Foundry.Domain/Design/ValueObjects/Lifecycle.cs"))
        self.assertEqual("value-objects-m-z", shards.owner("src/Foundry.Domain/Design/ValueObjects/Member.cs"))

    def test_each_file_of_the_combined_report_comes_from_its_owner(self):
        everywhere_ignored = {path: "Ignored" for path in SOURCES}
        reports = {name: report(everywhere_ignored) for name in shards.SHARDS}
        for path in SOURCES:
            reports[shards.owner(path)]["files"][ROOT + path] = {"mutants": [{"status": "Killed"}]}

        combined = shards.combine(reports)

        self.assertEqual(sorted(SOURCES), list(combined["files"]))
        self.assertTrue(all(content["mutants"][0]["status"] == "Killed" for content in combined["files"].values()))
        self.assertEqual("2", combined["schemaVersion"])

    def test_combine_refuses_a_missing_shard(self):
        script = Path(__file__).resolve().parent / "shards.py"
        result = subprocess.run([sys.executable, str(script), "combine", "--output", "/dev/null", "application=/dev/null"],
                                capture_output=True, text=True, check=False)
        self.assertNotEqual(0, result.returncode)
        self.assertIn("missing shards", result.stderr)

    def test_the_names_are_the_job_matrix(self):
        script = Path(__file__).resolve().parent / "shards.py"
        names = subprocess.run([sys.executable, str(script), "names"], capture_output=True, text=True, check=True).stdout
        self.assertEqual(list(shards.SHARDS), json.loads(names))


if __name__ == "__main__":
    unittest.main()
