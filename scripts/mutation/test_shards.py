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
    "src/Foundry.Infrastructure/TeamContext/Skills.cs",
    "src/Foundry.Infrastructure/Proposals/Store.cs",
    "src/Foundry.Infrastructure/Checks/Check.cs",
    "src/Foundry.Infrastructure/Microcks/Client.cs",
    "src/Foundry.Infrastructure/GitHub/Forge.cs",
    "src/Foundry.Infrastructure/Yaml/Reader.cs",
    "src/Foundry.Infrastructure/AssemblyMarker.cs",
]


def report(statuses_by_file):
    return {
        "schemaVersion": "2",
        "files": {ROOT + path: {"mutants": [{"status": status}]} for path, status in statuses_by_file.items()},
        "testFiles": {},
    }


class ShardsTest(unittest.TestCase):
    def test_every_source_of_api_and_infrastructure_has_one_shard(self):
        self.assertEqual(
            ["api-traffic", "api-other", "api-other", "infrastructure-team-context-and-traffic",
             "infrastructure-design-and-proposal", "infrastructure-ai-checks-and-audits",
             "infrastructure-openapi-microcks-and-correction", "infrastructure-forges-and-imports",
             "infrastructure-other", "infrastructure-other"],
            [shards.owner(path) for path in SOURCES])

    def test_a_file_outside_api_and_infrastructure_has_no_shard(self):
        self.assertIsNone(shards.owner("src/Foundry.Domain/Marker.cs"))

    def test_the_mutate_options_exclude_what_another_shard_owns(self):
        self.assertEqual(["**/src/Foundry.Api/**/*.cs", "!**/src/Foundry.Api/Traffic/**/*.cs"], shards.mutate("api-other"))

    def test_each_shard_mutates_one_project(self):
        self.assertEqual("Foundry.Api", shards.project("api-traffic"))
        self.assertEqual("Foundry.Infrastructure", shards.project("infrastructure-other"))

    def test_the_folders_of_infrastructure_are_split_without_overlap(self):
        included = [folder for name, (folders, _) in shards.SHARDS.items() if name != "infrastructure-other"
                    for folder in folders if folder.startswith(shards.INFRA)]
        self.assertEqual(sorted(included), sorted(shards.SHARDS["infrastructure-other"][1]))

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
