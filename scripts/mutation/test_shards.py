import json
import subprocess
import sys
import tempfile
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
        sizes = shards.sources()
        owned = [path for files in shards.share(sizes).values() for path in files]
        self.assertIn("src/Foundry.Api/Program.cs", owned)
        self.assertEqual(sorted(sizes), sorted(owned))

    def test_only_the_sources_of_api_are_shared_out(self):
        with tempfile.TemporaryDirectory() as root:
            for path in ["src/Foundry.Api/Program.cs", "src/Foundry.Api/obj/Release/Generated.cs", "src/Foundry.Domain/Other.cs"]:
                file = Path(root) / path
                file.parent.mkdir(parents=True, exist_ok=True)
                file.write_text("code", encoding="utf-8")
            self.assertEqual(["src/Foundry.Api/Program.cs"], list(shards.sources(root)))

    def test_a_dense_file_weighs_more_than_a_longer_one_full_of_comments(self):
        self.assertGreater(shards.weight("return a < b && c > d || !e;"), shards.weight("// a < b && c > d\n" * 50 + "return a;"))

    def test_a_large_folder_is_spread_over_the_shards(self):
        sizes = {f"src/Foundry.Api/Security/{number}.cs": 100 for number in range(2 * shards.COUNT)}
        self.assertEqual({2}, {len(files) for files in shards.share(sizes).values()})

    def test_the_share_does_not_depend_on_the_order_of_the_files(self):
        sizes = shards.sources()
        self.assertEqual(shards.share(sizes), shards.share(dict(reversed(sizes.items()))))

    def test_the_mutate_options_are_the_files_of_the_shard(self):
        self.assertEqual(["**/src/Foundry.Api/A.cs", "**/src/Foundry.Api/B.cs"], shards.mutate(["src/Foundry.Api/B.cs", "src/Foundry.Api/A.cs"]))

    def test_each_file_of_the_combined_report_comes_from_its_owner(self):
        everywhere_ignored = {path: "Ignored" for path in SOURCES}
        shared = shards.share(dict.fromkeys(SOURCES, 1))
        reports = {name: report(everywhere_ignored) for name in shards.NAMES}
        for path in SOURCES:
            owner = next(name for name, files in shared.items() if path in files)
            reports[owner]["files"][ROOT + path] = {"mutants": [{"status": "Killed"}]}

        combined = shards.combine(reports, shared)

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
        pairs = [f"{name}=/etc/passwd" for name in shards.NAMES]
        result = subprocess.run([sys.executable, str(script), "combine", "--output", "StrykerOutput/never-written.json", *pairs],
                                capture_output=True, text=True, check=False, cwd=script.parents[2])
        self.assertNotEqual(0, result.returncode)
        self.assertIn("is outside", result.stderr)

    def test_the_names_are_the_job_matrix(self):
        script = Path(__file__).resolve().parent / "shards.py"
        names = subprocess.run([sys.executable, str(script), "names"], capture_output=True, text=True, check=True).stdout
        self.assertEqual(shards.NAMES, json.loads(names))


if __name__ == "__main__":
    unittest.main()
