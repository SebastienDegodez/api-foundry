import contextlib
import io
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


def covered(folder, *tests, project="Foundry.Domain"):
    return report(mutant("Killed", coveredBy=list(tests)), path=f"src/{project}/{folder}/File.cs")["files"]


class PlanTest(unittest.TestCase):
    TESTS = tests_of({"N.Team": 2, "N.Design": 1})

    def planned(self, *files, tests=None, last=None):
        """The parts by name; without `last`, the last complete run had every test."""
        together, tests = {path: content for each in files for path, content in each.items()}, tests or self.TESTS
        before = tests if last is None else last
        last = [{"tests": {"Foundry.Domain": [run_parts.method(test) for test in before]}}]
        return {part["name"]: part["tests"] for part in run_parts.plan({"files": together}, tests, last)}

    def placed(self, *files, tests=None):
        return {name: each for name, each in self.planned(*files, tests=tests).items() if name != run_parts.EVERY_CONTEXT}

    def test_the_use_cases_and_the_model_of_a_context_are_in_one_part(self):
        parts = self.placed(covered("TeamContext", "N.Team-0", "N.Team-1"), covered("TeamSpace/Join", "N.Team-1", project="Foundry.Application"),
                             covered("Design", "N.Design-0"))
        self.assertEqual({"Team context": {"Foundry.Domain": ["N.Team.M0", "N.Team.M1"], "Foundry.Application": ["N.Team.M1"]},
                          "Test design": {"Foundry.Domain": ["N.Design.M0"]}}, parts)

    def test_a_test_that_covers_two_contexts_runs_for_both(self):
        parts = self.planned(covered("TeamContext", "N.Team-0", "N.Team-1"), covered("Design", "N.Design-0", "N.Team-1"))
        self.assertEqual(["N.Design.M0", "N.Team.M1"], parts["Test design"]["Foundry.Domain"])
        self.assertEqual(["N.Team.M0", "N.Team.M1"], parts["Team context"]["Foundry.Domain"])

    def test_a_test_known_only_as_a_killer_runs(self):
        killed = report(mutant("Killed", killedBy=["N.Design-0"]), path="src/Foundry.Domain/Design/A.cs")["files"]
        parts = self.planned(killed, covered("TeamContext", "N.Team-0", "N.Team-1"))
        self.assertEqual({"Foundry.Domain": ["N.Design.M0"]}, parts["Test design"])

    def test_a_test_the_report_knows_nothing_of_runs_for_every_context(self):
        parts = self.planned(covered("TeamContext", "N.Team-0", "N.Team-1"))
        self.assertEqual({"Foundry.Domain": ["N.Design.M0"], "Foundry.Application": ["N.Design.M0"]}, parts[run_parts.EVERY_CONTEXT])

    def test_a_test_written_since_the_last_complete_run_runs_for_every_context(self):
        parts = self.planned(covered("TeamContext", "N.Team-0", "N.Team-1", "N.Design-0"), last=self.TESTS[:2])
        self.assertEqual(["N.Team.M0", "N.Team.M1"], parts["Team context"]["Foundry.Domain"])
        self.assertEqual(["N.Design.M0"], parts[run_parts.EVERY_CONTEXT]["Foundry.Domain"])

    def test_a_context_that_no_test_covers_is_still_mutated(self):
        parts = self.planned(covered("TeamContext", "N.Team-0", "N.Team-1", "N.Design-0"), covered("Design"))
        self.assertEqual(["N.Design.M0"], parts[run_parts.EVERY_CONTEXT]["Foundry.Domain"])

    def test_a_file_at_the_root_of_its_project_is_in_no_context(self):
        root = report(mutant("Killed", coveredBy=["N.Team-0", "N.Team-1", "N.Design-0"]), path="src/Foundry.Domain/Marker.cs")["files"]
        self.assertEqual({}, self.placed(root))

    def test_a_new_row_of_a_known_test_runs_with_its_other_rows(self):
        rows = [dict(test, Method="M") for test in tests_of({"N.Team": 6})]
        parts = self.placed(covered("TeamContext", *(row["ID"] for row in rows[:5])), tests=rows)
        self.assertEqual({"Team context": {"Foundry.Domain": ["N.Team.M"]}}, parts)

    def test_a_test_deleted_since_the_report_is_left_out(self):
        tests = tests_of({"N.Team": 5})
        parts = self.placed(covered("TeamContext", "N.Deleted-0", *(test["ID"] for test in tests)), tests=tests)
        self.assertEqual({"Team context": {"Foundry.Domain": [f"N.Team.M{number}" for number in range(5)]}}, parts)

    def test_without_a_usable_report_every_test_runs_for_every_context(self):
        known = covered("TeamContext", "N.Team-0", *(f"other-{number}" for number in range(9)))  # most tests of the report are not those of the build
        for parts in (self.planned({}), self.planned(known), self.planned(covered("TeamContext", "N.Team-0"), last=[])):
            self.assertEqual({run_parts.EVERY_CONTEXT: {project: ["N.Design.M0", "N.Team.M0", "N.Team.M1"] for project in run_parts.PROJECTS}}, parts)

    def test_a_context_that_many_tests_cover_is_split_without_losing_a_test(self):
        tests = tests_of({f"N.C{number:03}": 1 + number % 7 for number in range(500)})
        parts = self.placed(covered("Design", *(test["ID"] for test in tests)), tests=tests)
        self.assertEqual([f"Test design {number}/4" for number in range(1, 5)], list(parts))
        held = [part["Foundry.Domain"] for part in parts.values()]
        self.assertEqual(sorted(run_parts.method(test) for test in tests), sorted(name for names in held for name in names))
        self.assertLessEqual(max(map(len, held)), run_parts.TESTS)

    def test_the_rows_of_a_theory_stay_in_one_part(self):
        tests = [dict(test, Method="M") for test in tests_of({"N.A": 1, "N.Large": 1000, "N.Z": 1})]
        parts = self.placed(covered("Design", *(test["ID"] for test in tests)), tests=tests)
        self.assertEqual(Counter(["N.A.M", "N.Large.M", "N.Z.M"]), Counter(name for part in parts.values() for name in part["Foundry.Domain"]))

    def test_each_part_has_its_own_id(self):
        ids = [part["id"] for part in run_parts.plan({"files": covered("TeamContext", "N.Team-0", "N.Team-1")}, self.TESTS, [{"tests": {"Foundry.Domain": ["N.Team.M0", "N.Team.M1"]}}])]
        self.assertEqual(["team-context-1", "every-context-tests-not-placed-yet-1"], ids)


class FoldersTest(unittest.TestCase):
    def test_every_folder_of_the_model_and_of_the_use_cases_has_its_context(self):
        folders = {folder.name for project in run_parts.PROJECTS for folder in (Path(REPOSITORY) / "src" / project).iterdir()
                   if folder.is_dir() and folder.name not in ("bin", "obj")}
        self.assertEqual(set(run_parts.CONTEXTS), folders)

    def test_a_part_mutates_the_folders_of_its_context(self):
        self.assertEqual(["**/src/Foundry.Application/TeamContext/**/*.cs", "**/src/Foundry.Application/TeamSpace/**/*.cs"],
                         run_parts.folders_of("Team context", "Foundry.Application"))

    def test_a_context_not_named_yet_keeps_the_name_of_its_folder(self):
        self.assertEqual(["**/src/Foundry.Domain/Billing/**/*.cs"], run_parts.folders_of("Billing", "Foundry.Domain"))

    def test_the_tests_of_every_context_run_against_the_whole_project(self):
        self.assertEqual([], run_parts.folders_of(run_parts.EVERY_CONTEXT, "Foundry.Domain"))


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
    def setUp(self):
        folder = tempfile.TemporaryDirectory(dir=REPOSITORY)
        self.addCleanup(folder.cleanup)
        self.folder = Path(folder.name)
        self.write("main.json", {"files": covered("TeamContext", "N.Team-0", "N.Team-1")})
        self.write("tests.json", tests_of({"N.Team": 2, "N.Design": 1}))
        self.write("last.json", [{"tests": {"Foundry.Domain": ["N.Team.M0", "N.Team.M1", "N.Design.M0"]}}])
        self.write("stryker.json", {"stryker-config": {"test-runner": "mtp"}})

    def write(self, name, content):
        (self.folder / name).parent.mkdir(exist_ok=True)
        (self.folder / name).write_text(json.dumps(content), encoding="utf-8")

    def run_command(self, command, **options):
        arguments = [text for option, value in options.items() for text in (f"--{option}", str(value))]
        printed = io.StringIO()
        with contextlib.redirect_stdout(printed):
            code = run_parts.main([command, *arguments])
        return code, printed.getvalue()

    def plan(self, main="main.json", last="last.json"):
        return json.loads(self.run_command("plan", main=self.folder / main, last=self.folder / last, tests=self.folder / "tests.json", output=self.folder / "plan.json")[1])

    def config(self, part, project):
        code, _ = self.run_command("config", plan=self.folder / "plan.json", part=part, project=project,
                                   config=self.folder / "stryker.json", output=self.folder / "config.json")
        return code, json.loads((self.folder / "config.json").read_text(encoding="utf-8"))["stryker-config"] if code == 0 else None

    def test_the_jobs_are_named_after_their_context(self):
        self.assertEqual([{"id": "team-context-1", "name": "Team context"},
                          {"id": "every-context-tests-not-placed-yet-1", "name": run_parts.EVERY_CONTEXT}], self.plan())

    def test_without_the_report_of_main_or_the_last_plan_every_context_runs_together(self):
        for missing in ({"main": "missing.json"}, {"last": "missing.json"}):
            self.assertEqual([run_parts.EVERY_CONTEXT], [job["name"] for job in self.plan(**missing)])

    def test_a_part_gets_its_tests_and_the_folders_of_its_context(self):
        self.plan()
        self.assertEqual((0, {"test-runner": "mtp", "test-case-filter": "FullyQualifiedName~N.Team.M0|FullyQualifiedName~N.Team.M1",
                              "mutate": ["**/src/Foundry.Domain/TeamContext/**/*.cs", "**/src/Foundry.Domain/TeamSpace/**/*.cs"]}),
                         self.config("team-context-1", "Foundry.Domain"))

    def test_a_project_that_the_tests_of_the_part_do_not_cover_does_not_run(self):
        self.plan()
        self.assertEqual((run_parts.NOTHING_TO_RUN, None), self.config("team-context-1", "Foundry.Application"))

    def test_a_missing_report_fails(self):
        jobs = self.plan()
        for job in jobs:
            self.write(f"mutation-part-{job['id']}/mutation-report.json", report(mutant("Killed")))
        command = {"output": self.folder / "all.json", "plan": self.folder / "plan.json", "folder": self.folder}
        self.assertEqual(0, self.run_command("combine", **command)[0])
        (self.folder / f"mutation-part-{jobs[-1]['id']}" / "mutation-report.json").unlink()
        with self.assertRaises(FileNotFoundError):
            self.run_command("combine", **command)

    def test_the_reports_given_are_combined(self):
        self.write("domain.json", report(mutant("Killed")))
        self.write("application.json", report(mutant("Killed"), path="src/Foundry.Application/Use.cs"))
        run_parts.main(["combine", "--output", str(self.folder / "all.json"), str(self.folder / "domain.json"), str(self.folder / "application.json")])
        self.assertEqual(["src/Foundry.Application/Use.cs", PATH], list(json.loads((self.folder / "all.json").read_text(encoding="utf-8"))["files"]))


if __name__ == "__main__":
    unittest.main()
