import json
import subprocess
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import shards  # noqa: E402

ROOT = "/home/runner/work/api-foundry/api-foundry/"
SOURCES = [
    "src/Foundry.Api/Traffic/TrafficRoutes.cs",
    "src/Foundry.Api/Program.cs",
    "src/Foundry.Api/Proposals/ProposalRoutes.cs",
]


def report(statuses_by_file):
    return {
        "schemaVersion": "2",
        "files": {ROOT + path: {"mutants": [{"status": status}]} for path, status in statuses_by_file.items()},
        "testFiles": {},
    }


class ShardsTest(unittest.TestCase):
    def test_every_source_of_api_has_one_shard(self):
        self.assertEqual(["api-traffic", "api-other", "api-other"], [shards.owner(path) for path in SOURCES])

    def test_a_file_outside_api_has_no_shard(self):
        self.assertIsNone(shards.owner("src/Foundry.Infrastructure/AssemblyMarker.cs"))

    def test_the_mutate_options_exclude_what_another_shard_owns(self):
        self.assertEqual(["**/src/Foundry.Api/**/*.cs", "!**/src/Foundry.Api/Traffic/**/*.cs"], shards.mutate("api-other"))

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
        never_written = "StrykerOutput/never-written.json"
        result = subprocess.run([sys.executable, str(script), "combine", "--output", never_written, "application=" + never_written],
                                capture_output=True, text=True, check=False, cwd=script.parents[2])
        self.assertNotEqual(0, result.returncode)
        self.assertIn("missing shards", result.stderr)

    def test_combine_refuses_a_report_outside_the_repository(self):
        script = Path(__file__).resolve().parent / "shards.py"
        pairs = [f"{name}=/etc/passwd" for name in shards.SHARDS]
        result = subprocess.run([sys.executable, str(script), "combine", "--output", "StrykerOutput/never-written.json", *pairs],
                                capture_output=True, text=True, check=False, cwd=script.parents[2])
        self.assertNotEqual(0, result.returncode)
        self.assertIn("is outside", result.stderr)

    def test_the_names_are_the_job_matrix(self):
        script = Path(__file__).resolve().parent / "shards.py"
        names = subprocess.run([sys.executable, str(script), "names"], capture_output=True, text=True, check=True).stdout
        self.assertEqual(list(shards.SHARDS), json.loads(names))


if __name__ == "__main__":
    unittest.main()
