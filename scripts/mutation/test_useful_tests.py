import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import useful_tests  # noqa: E402
from paths import REPOSITORY  # noqa: E402

ORDER = "src/Foundry.Domain/Design/Order.cs"
PRICE = "src/Foundry.Domain/Design/Price.cs"
UNIT = "tests/Foundry.UnitTest/"


def mutant(status="Killed", covered=(), killed=(), replacement="<"):
    return {"status": status, "mutatorName": "Equality mutation", "replacement": replacement,
            "coveredBy": list(covered), "killedBy": list(killed),
            "location": {"start": {"line": 1, "column": 2}, "end": {"line": 1, "column": 5}}}


def report(files):
    return {"files": {"/home/runner/work/x/x/" + path: {"mutants": mutants} for path, mutants in files.items()}}


def listed(*names):
    """The tests of the build: the id of a test is its short name."""
    tests = []
    for name in names:
        type_name, _, method = name.rpartition(".")
        tests.append({"ID": method, "Class": "Foundry.UnitTest." + type_name, "Method": method})
    return tests


class SelectionTest(unittest.TestCase):
    TESTS = listed("Design.OrderTests.a", "Design.OrderTests.b", "Design.PriceTests.c", "Design.OrderFeature.s",
                   *(f"Traffic.FlowTests.t{number}" for number in range(16)))

    def setUp(self):
        folder = tempfile.TemporaryDirectory(dir=REPOSITORY)
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        self.file(UNIT + "Design/OrderTests.cs", "namespace Foundry.UnitTest.Design;\npublic sealed class OrderTests { Basket x; }\n")
        self.file(UNIT + "Design/PriceTests.cs", "namespace Foundry.UnitTest.Design;\npublic sealed class PriceTests { Prices x; }\n")
        self.file(UNIT + "Design/OrderSteps.cs", "namespace Foundry.UnitTest.Design;\n[Binding]\npublic sealed class OrderSteps { Invoice x; }\n")
        self.file(UNIT + "Design/Prices.cs", "namespace Foundry.UnitTest.Design;\ninternal static class Prices;\n")
        self.file(UNIT + "obj/Release/net10.0/Design/order.feature.cs", "namespace Foundry.UnitTest.Design\n{\n  public partial class OrderFeature {}\n}")

    def file(self, path, text):
        (self.root / path).parent.mkdir(parents=True, exist_ok=True)
        (self.root / path).write_text(text)

    def select(self, main, *changed, project="Foundry.Domain"):
        return useful_tests.select(main, changed, self.TESTS, str(self.root), project)

    def test_keeps_the_tests_that_cover_a_changed_source_file(self):
        main = report({ORDER: [mutant(covered=["a", "b"], killed=["a"])], PRICE: [mutant(covered=["c"], killed=["c"])]})

        self.assertEqual({"a", "b"}, self.select(main, ORDER))

    def test_leaves_out_the_source_files_of_the_other_project(self):
        main = report({ORDER: [mutant(covered=["a"])]})

        self.assertEqual(set(), self.select(main, ORDER, project="Foundry.Application"))

    def test_keeps_only_the_killers_of_a_mutant_that_many_tests_cover(self):
        main = report({ORDER: [mutant(covered=["a", "b", "c"], killed=["c"])]})

        self.assertEqual({"c"}, self.select(main, ORDER))

    def test_keeps_the_tests_that_name_a_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Basket.cs", "public sealed record Basket;")

        self.assertEqual({"a", "b"}, self.select(report({}), "src/Foundry.Domain/Design/Basket.cs"))

    def test_keeps_the_scenarios_whose_steps_name_a_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Invoice.cs", "public readonly record struct Invoice;")

        self.assertEqual({"s"}, self.select(report({}), "src/Foundry.Domain/Design/Invoice.cs"))

    def test_keeps_the_tests_of_a_changed_test_class(self):
        self.assertEqual({"a", "b"}, self.select(report({}), UNIT + "Design/OrderTests.cs"))

    def test_keeps_the_scenarios_of_a_changed_feature(self):
        self.assertEqual({"s"}, self.select(report({}), UNIT + "Design/order.feature"))

    def test_keeps_the_scenarios_beside_changed_steps(self):
        self.assertEqual({"s"}, self.select(report({}), UNIT + "Design/OrderSteps.cs"))

    def test_keeps_the_tests_that_name_a_changed_helper(self):
        self.assertEqual({"c"}, self.select(report({}), UNIT + "Design/Prices.cs"))

    def test_leaves_out_a_deleted_file(self):
        self.assertEqual(set(), self.select(report({}), UNIT + "Design/Gone.cs", "src/Foundry.Domain/Gone.cs"))

    def test_leaves_out_the_tests_that_no_longer_exist(self):
        main = report({ORDER: [mutant(covered=["a", "gone"], killed=["gone"])]})

        self.assertEqual({"a"}, self.select(main, ORDER))

    def test_trusts_the_report_only_when_the_build_has_most_of_its_tests(self):
        main = report({ORDER: [mutant(covered=["a", "b", "x", "y"])]})

        self.assertFalse(useful_tests.recognised(main, self.TESTS))
        self.assertTrue(useful_tests.recognised(report({ORDER: [mutant(covered=["a", "b"])]}), self.TESTS))
        self.assertFalse(useful_tests.recognised(report({}), self.TESTS))


class ConfigurationTest(unittest.TestCase):
    def test_names_each_method_once_in_the_filter_and_keeps_the_other_settings(self):
        tests = listed("Design.OrderTests.a") + [{"ID": "a2", "Class": "Foundry.UnitTest.Design.OrderTests", "Method": "a"}]

        config = useful_tests.configuration({"stryker-config": {"test-runner": "mtp"}}, tests, {"a", "a2"})

        self.assertEqual({"stryker-config": {"test-runner": "mtp",
                                             "test-case-filter": "FullyQualifiedName~Foundry.UnitTest.Design.OrderTests.a"}}, config)


class VerdictTest(unittest.TestCase):
    """A mutant of an unchanged file is tested again because a changed test covers it, perhaps without its killer."""

    def settle(self, main, run, ran, changed=()):
        settled = useful_tests.settle(report({PRICE: [run]}), report({PRICE: [main]}), list(changed), ran)
        return next(iter(settled["files"].values()))["mutants"][0]["status"]

    def test_keeps_the_verdict_of_main_when_its_killers_did_not_run(self):
        self.assertEqual("Killed", self.settle(mutant(killed=["c"]), mutant("Survived"), {"a"}))

    def test_keeps_the_timeout_of_main_which_names_no_killer(self):
        self.assertEqual("Timeout", self.settle(mutant("Timeout"), mutant("Survived"), {"a"}))

    def test_keeps_the_verdict_of_main_when_one_of_its_killers_did_not_run(self):
        self.assertEqual("Killed", self.settle(mutant(killed=["b", "c"]), mutant("Survived"), {"a", "b"}))

    def test_takes_the_new_verdict_when_every_killer_ran(self):
        self.assertEqual("Survived", self.settle(mutant(killed=["b", "c"]), mutant("Survived"), {"a", "b", "c"}))

    def test_takes_the_new_verdict_in_a_changed_file(self):
        self.assertEqual("Survived", self.settle(mutant(killed=["c"]), mutant("Survived"), {"a"}, [PRICE]))

    def test_takes_a_new_kill(self):
        self.assertEqual("Killed", self.settle(mutant("Survived"), mutant("Killed"), {"a"}))


if __name__ == "__main__":
    unittest.main()
