import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import shard  # noqa: E402
import union  # noqa: E402


class ShardTest(unittest.TestCase):
    def test_each_file_goes_to_exactly_one_shard(self):
        files = [(f"src/Foundry.Domain/F{index}.cs", index * 10) for index in range(30)]
        parts = shard.shards(files, 4)
        listed = [path for part in parts for path in part]
        self.assertEqual(sorted(listed), sorted(path for path, _ in files))

    def test_the_shards_weigh_about_the_same(self):
        files = [(f"src/Foundry.Domain/F{index}.cs", 100 + index) for index in range(40)]
        sizes = dict(files)
        loads = [sum(sizes[path] for path in part) for part in shard.shards(files, 4)]
        self.assertLess(max(loads) - min(loads), 200)

    def test_the_same_files_always_give_the_same_shards(self):
        files = [(f"src/Foundry.Application/F{index}.cs", 7) for index in range(9)]
        self.assertEqual(shard.shards(files, 3), shard.shards(list(reversed(files)), 3))


class UnionTest(unittest.TestCase):
    def test_the_files_and_tests_of_the_shards_are_united(self):
        first = {"schemaVersion": "2", "files": {"a.cs": {"mutants": []}}, "testFiles": {"t1.cs": {"tests": []}}}
        second = {"schemaVersion": "2", "files": {"b.cs": {"mutants": []}}, "testFiles": {"t1.cs": {"tests": []}}}
        united = union.unite([first, second])
        self.assertEqual(sorted(united["files"]), ["a.cs", "b.cs"])
        self.assertEqual(list(united["testFiles"]), ["t1.cs"])

    def test_a_file_in_two_shards_is_refused(self):
        report = {"files": {"a.cs": {"mutants": []}}, "testFiles": {}}
        with self.assertRaises(ValueError):
            union.unite([report, report])


if __name__ == "__main__":
    unittest.main()
