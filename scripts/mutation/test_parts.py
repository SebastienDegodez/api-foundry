import json
import sys
import tempfile
import unittest
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import parts as run_parts  # noqa: E402
from paths import REPOSITORY  # noqa: E402

PATH = "src/Foundry.Domain/Order.cs"


def tests_of(sizes):
    return [{"ID": f"{name}-{number}", "Class": name, "Method": f"M{number}"} for name, size in sizes.items() for number in range(size)]


def mutant(status, column=1, **tests):
    location = {"start": {"line": 1, "column": column}, "end": {"line": 1, "column": column + 1}}
    return dict({"id": "1", "mutatorName": "Boolean", "replacement": "true", "location": location, "status": status}, **tests)


def report(*mutants, path=PATH, tests=()):
    return {"schemaVersion": "2", "files": {"/runner/" + path: {"source": "code", "mutants": list(mutants)}},
            "testFiles": {"/runner/tests/T.cs": {"tests": [{"id": test, "name": test} for test in tests]}}}


def combined(*reports):
    return run_parts.combine(list(reports))["files"][PATH]["mutants"]


class ShareTest(unittest.TestCase):
    def test_each_class_is_in_one_part(self):
        sizes = {f"N.C{number:03}": 1 + number % 7 for number in range(200)}
        placed = [name for classes in run_parts.share(tests_of(sizes)).values() for name in classes]
        self.assertEqual(sorted(sizes), sorted(placed))

    def test_the_parts_hold_about_as_many_tests(self):
        sizes = {f"N.C{number:03}": 1 + number % 7 for number in range(200)}
        held = [sum(sizes[name] for name in classes) for classes in run_parts.share(tests_of(sizes)).values()]
        self.assertLess(max(held) - min(held), 15)

    def test_a_class_larger_than_a_part_stays_whole(self):
        parts = run_parts.share(tests_of({"N.A": 1, "N.Large": 1000, "N.Z": 1}))
        self.assertEqual(Counter(["N.A", "N.Large", "N.Z"]), Counter(name for classes in parts.values() for name in classes))

    def test_the_filter_does_not_take_a_class_whose_name_only_starts_the_same(self):
        config = run_parts.configuration({"stryker-config": {"test-runner": "mtp"}}, ["N.Order", "N.Price"])
        self.assertEqual({"test-runner": "mtp", "test-case-filter": "FullyQualifiedName~N.Order.|FullyQualifiedName~N.Price."},
                         config["stryker-config"])


class CombineTest(unittest.TestCase):
    def test_a_mutant_that_one_part_kills_is_killed(self):
        for others in ("Survived", "NoCoverage"):
            for reports in ([mutant(others)], [mutant("Killed")]), ([mutant("Killed")], [mutant(others)]):
                self.assertEqual("Killed", combined(*(report(*mutants) for mutants in reports))[0]["status"])

    def test_a_mutant_covered_by_one_part_that_does_not_kill_it_survives(self):
        self.assertEqual("Survived", combined(report(mutant("NoCoverage")), report(mutant("Survived")))[0]["status"])

    def test_a_mutant_that_stops_the_test_process_in_one_part_stays_out_of_the_score(self):
        self.assertEqual("RuntimeError", combined(report(mutant("Survived")), report(mutant("RuntimeError")))[0]["status"])

    def test_the_tests_of_every_part_are_kept(self):
        result = combined(report(mutant("Killed", coveredBy=["a", "b"], killedBy=["b"])),
                          report(mutant("Killed", coveredBy=["c"], killedBy=["c"])))[0]
        self.assertEqual((["a", "b", "c"], ["b", "c"]), (result["coveredBy"], result["killedBy"]))

    def test_two_mutants_stay_two(self):
        self.assertEqual(["Killed", "Survived"],
                         [each["status"] for each in combined(report(mutant("Killed"), mutant("Survived", column=9)))])

    def test_a_mutant_no_part_tests_keeps_its_status(self):
        self.assertEqual("Ignored", combined(report(mutant("Ignored")), report(mutant("Ignored")))[0]["status"])

    def test_the_projects_and_the_test_files_are_united(self):
        result = run_parts.combine([report(mutant("Killed"), tests=["a"]),
                                     report(mutant("Killed"), path="src/Foundry.Application/Use.cs", tests=["b"])])
        self.assertEqual(["src/Foundry.Application/Use.cs", PATH], list(result["files"]))
        self.assertEqual(["a", "b"], [test["id"] for test in result["testFiles"]["tests/T.cs"]["tests"]])


class CommandTest(unittest.TestCase):
    def test_a_missing_report_fails(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as folder:
            jobs = [f"mutation-part-{project}-{part}" for project in run_parts.PROJECTS for part in run_parts.PARTS]
            for job in jobs:
                (Path(folder) / job).mkdir()
                (Path(folder) / job / "mutation-report.json").write_text(json.dumps(report(mutant("Killed"))), encoding="utf-8")
            command = ["combine", "--output", f"{folder}/all.json", folder]
            self.assertEqual(0, run_parts.main(command))
            (Path(folder) / jobs[-1] / "mutation-report.json").unlink()
            with self.assertRaises(FileNotFoundError):
                run_parts.main(command)


if __name__ == "__main__":
    unittest.main()
