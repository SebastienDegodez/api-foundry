import argparse
import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import rescue  # noqa: E402
from paths import REPOSITORY  # noqa: E402

SOURCE = "namespace A;\nclass B { bool C(int x) => x > 1; }\n"


def mutant(status, replacement="<", line=2, column=28, end_column=33):
    return {"status": status, "mutatorName": "Equality mutation", "replacement": replacement,
            "location": {"start": {"line": line, "column": column}, "end": {"line": line, "column": end_column}}}


def unit_report(files):
    return {"files": {"/home/runner/work/api-foundry/api-foundry/" + path: {"mutants": mutants}
                      for path, mutants in files.items()}}


class RescueTest(unittest.TestCase):
    def test_spans_the_characters_of_each_survivor_of_domain_and_application(self):
        report = unit_report({
            "src/Foundry.Domain/B.cs": [mutant("Survived"), mutant("Killed", ">")],
            "src/Foundry.Api/P.cs": [mutant("Survived")],
        })
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as root:
            (Path(root) / "src/Foundry.Domain").mkdir(parents=True)
            (Path(root) / "src/Foundry.Domain/B.cs").write_text(SOURCE)

            patterns = rescue.mutate(report, set(), root)

            self.assertEqual([], rescue.mutate(report, set(), root, "Foundry.Application"))

        start = len("namespace A;\n") + 27 - rescue.MARGIN
        self.assertEqual([f"**/src/Foundry.Domain/B.cs{{{start}..{start + 5 + 2 * rescue.MARGIN}}}"], patterns)
        self.assertEqual("x > 1", SOURCE[start + rescue.MARGIN:start + rescue.MARGIN + 5])

    def test_the_parts_share_every_survivor_once(self):
        patterns = [f"**/{file}.cs{{{number}..{number + 9}}}" for file, spans in {"A": 3, "B": 2, "C": 1, "D": 1}.items() for number in range(spans)]
        parts = [rescue.slice_of(patterns, rescue.part_of(f"{number}/3")) for number in (1, 2, 3)]
        self.assertEqual([3, 2, 2], [len(part) for part in parts])
        self.assertEqual(sorted(patterns), sorted(sum(parts, [])))

    def test_a_file_stays_in_one_part_as_its_spans_may_overlap(self):
        patterns = ["**/A.cs{1..90}", "**/A.cs{5..20}", "**/B.cs{1..9}"]
        self.assertEqual([patterns[:2], patterns[2:]], [rescue.slice_of(patterns, (number, 2)) for number in (1, 2)])

    def test_refuses_a_part_that_does_not_exist(self):
        for text in ("0/3", "4/3", "2", "a/b"):
            with self.subTest(text), self.assertRaises(argparse.ArgumentTypeError):
                rescue.part_of(text)

    def test_a_file_changed_since_the_unit_report_is_left_out(self):
        report = unit_report({"src/Foundry.Application/U.cs": [mutant("NoCoverage")]})
        self.assertEqual({}, rescue.survivors(report, {"src/Foundry.Application/U.cs"}))

    def test_rescued_lists_the_survivors_the_api_run_detected(self):
        report = unit_report({"src/Foundry.Domain/B.cs": [mutant("Survived"), mutant("Survived", ">")]})
        api = unit_report({"src/Foundry.Domain/B.cs": [mutant("Killed"), mutant("Survived", ">"), mutant("Killed", "==")]})

        self.assertEqual([["src/Foundry.Domain/B.cs", "Equality mutation", "<", 2, 28, 2, 33]],
                         rescue.rescued(report, set(), [api]))

    def test_keeps_the_rescued_of_the_last_run_that_this_one_did_not_test_again(self):
        report = unit_report({"src/Foundry.Domain/B.cs": [mutant("Survived"), mutant("Survived", ">")]})
        rescued_before = [["src/Foundry.Domain/B.cs", "Equality mutation", replacement, 2, 28, 2, 33]
                          for replacement in ("<", ">", "gone")]
        api = unit_report({"src/Foundry.Domain/B.cs": [mutant("Ignored"), mutant("Survived", ">")]})

        self.assertEqual([rescued_before[0]], rescue.rescued(report, set(), [api], rescued_before))

    def test_keeps_the_rescued_of_a_file_changed_since_the_unit_report_until_the_next_one(self):
        report = unit_report({"src/Foundry.Domain/B.cs": [mutant("Survived")]})
        before = [["src/Foundry.Domain/B.cs", "Equality mutation", "<", 2, 28, 2, 33]]

        self.assertEqual(before, rescue.rescued(report, {"src/Foundry.Domain/B.cs"}, [], before))

    def test_forgets_the_rescued_of_a_file_changed_since_the_last_run(self):
        before = [["src/Foundry.Domain/B.cs", "Equality mutation", "<", 2, 28, 2, 33]]

        self.assertEqual([], rescue.unchanged(before, {"src/Foundry.Domain/B.cs"}))

    def test_without_a_unit_report_the_command_keeps_the_last_list_but_the_changed_files(self):
        kept, dropped = (["src/Foundry.Domain/" + name, "Equality mutation", "<", 2, 28, 2, 33] for name in ("A.cs", "B.cs"))
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            before, since, output = (Path(folder) / name for name in ("before.json", "since.txt", "out.json"))
            before.write_text(json.dumps([kept, dropped]))
            since.write_text("src/Foundry.Domain/B.cs\n")
            self.assertEqual(0, rescue.main(["rescued", "--before", str(before), "--changed-since-before", str(since),
                                             "--output", str(output)]))
            self.assertEqual([kept], json.loads(output.read_text()))

    def test_the_command_writes_the_rescued_list(self):
        report = unit_report({"src/Foundry.Domain/B.cs": [mutant("Survived")]})
        api = unit_report({"src/Foundry.Domain/B.cs": [mutant("Timeout")]})
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            paths = {name: Path(folder) / name for name in ("unit.json", "api.json", "changed.txt", "out.json")}
            paths["unit.json"].write_text(json.dumps(report))
            paths["api.json"].write_text(json.dumps(api))
            paths["changed.txt"].write_text("")
            self.assertEqual(0, rescue.main(["rescued", "--report", str(paths["unit.json"]), "--changed",
                                             str(paths["changed.txt"]), "--output", str(paths["out.json"]),
                                             str(paths["api.json"])]))
            self.assertEqual(1, len(json.loads(paths["out.json"].read_text())))


if __name__ == "__main__":
    unittest.main()
