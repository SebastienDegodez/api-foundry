import json
import sys
import tempfile
import unittest
import unittest.mock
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

    def test_leaves_out_the_few_rows_of_a_test_of_many_that_kill_nothing_in_a_changed_file(self):
        rows = [{"ID": f"r{number}", "Class": "Foundry.UnitTest.Design.SeedTests", "Method": "seed"} for number in range(100)]
        seeds = [row["ID"] for row in rows]
        for case, covered, killed, kept in (
                ("a stray row", ["a", "r1"], [], {"a"}),
                ("a row that kills", ["a", "r1"], ["r1"], {"a", "r1"}),
                ("the rows of a test that uses it", ["a", *seeds[:10]], [], {"a", *seeds[:10]})):
            with self.subTest(case):
                main = report({ORDER: [mutant(covered=covered, killed=killed)]})
                self.assertEqual(kept, useful_tests.select(main, [ORDER], self.TESTS + rows + listed(*(f"Other.T.o{n}" for n in range(50))),
                                                           str(self.root), "Foundry.Domain"))

    def test_keeps_the_tests_that_name_a_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Basket.cs", "public sealed record Basket;")

        self.assertEqual({"a", "b"}, self.select(report({}), "src/Foundry.Domain/Design/Basket.cs"))

    def test_keeps_the_tests_that_name_a_user_of_an_internal_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Weight.cs", "namespace X;\n\ninternal static class Weight;")
        self.file("src/Foundry.Domain/Design/Prices.cs", "public sealed class Prices { Weight x; }")
        self.file("src/Foundry.Domain/Design/Basket.cs", "public sealed record Basket;")

        self.assertEqual({"c"}, self.select(report({}), "src/Foundry.Domain/Design/Weight.cs"))

    def test_keeps_the_tests_that_cover_a_user_of_an_internal_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Weight.cs", "namespace X;\n\ninternal static class Weight;")
        self.file("src/Foundry.Domain/Design/Prices.cs", "public sealed class Prices { Weight x; }")
        main = report({"src/Foundry.Domain/Design/Prices.cs": [mutant(covered=["b"])]})

        self.assertEqual({"b"}, self.select(main, "src/Foundry.Domain/Design/Weight.cs"))
        self.assertEqual({"c"}, useful_tests.around_new("src/Foundry.Domain/Design/Weight.cs", useful_tests.UnitTests(self.TESTS, str(self.root)), str(self.root)))

    def test_leaves_out_the_users_of_a_public_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Weight.cs", "public sealed record Weight;")
        self.file("src/Foundry.Domain/Design/Prices.cs", "public sealed class Prices { Weight x; }")

        self.assertEqual(set(), self.select(report({}), "src/Foundry.Domain/Design/Weight.cs"))

    def test_reads_no_type_in_the_comments_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Rate.cs", "/// The interface Prices reads.\n/* a class Prices */\npublic sealed record Rate;")

        self.assertEqual(set(), self.select(report({}), "src/Foundry.Domain/Design/Rate.cs"))

    def test_keeps_the_scenarios_whose_steps_name_a_type_of_a_new_source_file(self):
        self.file("src/Foundry.Domain/Design/Invoice.cs", "public readonly record struct Invoice;")

        self.assertEqual({"s"}, self.select(report({}), "src/Foundry.Domain/Design/Invoice.cs"))

    def test_keeps_the_tests_of_a_changed_test_class(self):
        self.assertEqual({"a", "b"}, self.select(report({}), UNIT + "Design/OrderTests.cs"))

    def test_keeps_the_scenarios_of_a_changed_feature(self):
        self.assertEqual({"s"}, self.select(report({}), UNIT + "Design/order.feature"))

    def test_keeps_the_scenarios_beside_changed_steps(self):
        self.assertEqual({"s"}, self.select(report({}), UNIT + "Design/OrderSteps.cs"))

    def test_keeps_the_scenarios_elsewhere_that_use_a_changed_step(self):
        self.file(UNIT + "Design/order.feature", "  Alors la demande de Léa est refusée\n")
        self.file(UNIT + "Shared/RefusalSteps.cs", 'namespace Foundry.UnitTest.Shared;\n[Binding]\npublic sealed class RefusalSteps\n{\n'
                  '    [Then(@"^la demande de (\\S+) est refusée$")]\n    public void Refused() {}\n}\n')

        self.assertEqual({"s"}, self.select(report({}), UNIT + "Shared/RefusalSteps.cs"))

    def scoped(self, attributes):
        steps = "Design/Scoped/ScopedSteps.cs"
        self.file(UNIT + steps, f"namespace Foundry.UnitTest.Design.Scoped;\n[Binding]\n{attributes}public sealed class ScopedSteps\n{{\n"
                  '    [Given(@"^an order$")]\n    public void Order() {}\n}\n')
        self.file(UNIT + "Design/order.feature", "@orders @design\nFeature: Orders\n  Scenario: One\n    Given an order\n")
        return self.select(report({}), UNIT + steps)

    def test_leaves_out_the_scenarios_without_the_tag_the_changed_steps_are_scoped_to(self):
        self.assertEqual(set(), self.scoped('[Scope(Tag = "invoices")]\n'))

    def test_leaves_out_the_scenarios_beside_steps_scoped_to_another_tag(self):
        self.file(UNIT + "Design/order.feature", "@orders\nFeature: Orders\n  Scenario: One\n    Given an order\n")
        self.file(UNIT + "Design/OrderSteps.cs", 'namespace Foundry.UnitTest.Design;\n[Binding]\n[Scope(Tag = "invoices")]\npublic sealed class OrderSteps\n{\n'
                  '    [Given(@"^an order$")]\n    public void Order() {}\n}\n')

        self.assertEqual(set(), self.select(report({}), UNIT + "Design/OrderSteps.cs"))

    def test_keeps_the_tests_that_use_changed_steps_directly_or_through_a_helper(self):
        self.file(UNIT + "Shared/SampleSteps.cs", 'namespace Foundry.UnitTest.Shared;\n[Binding]\n[Scope(Tag = "samples")]\npublic sealed class SampleSteps\n{\n'
                  '    internal static string Sample() => "";\n}\n')
        self.file(UNIT + "Shared/Samples.cs", "namespace Foundry.UnitTest.Shared;\ninternal static class Samples { string x = SampleSteps.Sample(); }\n")
        self.file(UNIT + "Design/PriceTests.cs", "namespace Foundry.UnitTest.Design;\npublic sealed class PriceTests { Samples x; }\n")

        self.assertEqual({"c"}, self.select(report({}), UNIT + "Shared/SampleSteps.cs"))

    def test_keeps_the_scenarios_with_the_tag_of_changed_hooks(self):
        self.file(UNIT + "Design/order.feature", "@orders\nFeature: Orders\n  Scenario: One\n    Given an order\n")
        self.file(UNIT + "Shared/Hooks.cs", 'namespace Foundry.UnitTest.Shared;\n[Binding]\n[Scope(Tag = "orders")]\npublic sealed class Hooks\n{\n'
                  '    [BeforeScenario]\n    public void Start() {}\n}\n')

        self.assertEqual({"s"}, self.select(report({}), UNIT + "Shared/Hooks.cs"))

    def test_keeps_the_scenarios_with_a_tag_the_changed_steps_are_scoped_to(self):
        self.assertEqual({"s"}, self.scoped('[Scope(Tag = "invoices")]\n[Scope(Tag = "orders")]\n'))

    def test_keeps_every_scenario_that_uses_changed_steps_without_a_tag(self):
        self.assertEqual({"s"}, self.scoped(""))

    def test_keeps_the_tests_that_name_a_changed_helper(self):
        self.assertEqual({"c"}, self.select(report({}), UNIT + "Design/Prices.cs"))

    def test_reads_no_private_type_in_a_changed_helper(self):
        self.file(UNIT + "Design/Prices.cs", "namespace Foundry.UnitTest.Design;\npublic abstract class Prices\n{\n    private sealed record Basket(int Total);\n}\n")

        self.assertEqual({"c"}, self.select(report({}), UNIT + "Design/Prices.cs"))

    def test_reads_no_type_in_the_texts_of_a_changed_helper(self):
        for schema in ('"class Order"', '@"C:\\ ""x"" class Order"', '"""\n    enum Order { A }\n    """', '"\\"" + "class Order"'):
            with self.subTest(schema):
                self.file(UNIT + "Design/Prices.cs", f"namespace Foundry.UnitTest.Design;\npublic static class Prices {{ const string Text = {schema}; }}\npublic sealed class Tail;\n")

                self.assertEqual({"Prices", "Tail"}, useful_tests.declared((self.root / UNIT / "Design/Prices.cs").read_text()))

    def changed_since(self, before, after):
        path = UNIT + "Design/Prices.cs"
        self.file(path, after)
        return useful_tests.without_documentation_alone([path, ORDER], str(self.root), {path: before}.get)

    def test_leaves_out_a_test_file_whose_documentation_alone_changed(self):
        before = "/// <summary>Of REST.</summary>\nclass Prices\n{\n    int x;\n}\n"
        after = "/// <summary>Of REST\n/// and gRPC.</summary>\nclass Prices\n{\n    /// <summary>One.</summary>\n    int x;\n}\n"
        self.assertEqual([ORDER], self.changed_since(before, after))

    def test_keeps_a_test_file_whose_code_or_texts_changed(self):
        path = UNIT + "Design/Prices.cs"
        for before, after in (("class Prices { int x = 1; }", "class Prices { int x = 2; }"),
                              ('x = $"{string.Join(", ", c)}";', 'x = $"{string.Join(",", c)}";'), ('x = $"{F("//x")}"; A(1);', 'x = $"{F("//y")}"; A(2);'),
                              ('x = """\n// a\n""";', 'x = """\n// b\n""";'), ("#if A\nint x;", "#if A int x;"), (None, "class Prices { }")):
            with self.subTest(after):
                self.assertEqual([path, ORDER], self.changed_since(before, after))

    def test_keeps_a_source_file_whose_documentation_alone_changed(self):
        self.file(ORDER, "/// new\nclass Order;")
        self.assertEqual([ORDER], useful_tests.without_documentation_alone([ORDER], str(self.root), lambda path: "/// old\nclass Order;"))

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

    def mutated(self, main, *changed, project="Foundry.Domain"):
        return useful_tests.mutated(main, changed, self.TESTS, str(self.root), project)

    def test_mutates_the_whole_of_a_changed_source_file(self):
        self.file(ORDER, "a < b;\n")
        main = report({ORDER: [mutant(covered=["a"], killed=["a"])]})

        self.assertEqual([f"**/{ORDER}"], self.mutated(main, ORDER))
        self.assertEqual([], self.mutated(main, ORDER, project="Foundry.Application"))

    def test_leaves_out_a_deleted_source_file(self):
        self.assertEqual([], self.mutated(report({}), "src/Foundry.Domain/Gone.cs"))

    def test_mutates_in_an_unchanged_file_only_what_a_changed_test_may_decide(self):
        self.file(PRICE, "a < b;\n")
        for case, verdict, again in (
                ("it alone kills it", mutant(covered=["a", "c"], killed=["a"]), True),
                ("another test kills it", mutant(covered=["a", "c"], killed=["c"]), False),
                ("it survives and the test covers it", mutant("Survived", covered=["a", "c"]), True),
                ("it survives and the test does not cover it", mutant("Survived", covered=["c"]), False),
                ("a timeout that only this test covers", mutant("Timeout", covered=["a"]), True),
                ("a timeout that another test covers too", mutant("Timeout", covered=["a", "c"]), True),
                ("never tested", mutant("CompileError"), False)):
            with self.subTest(case):
                spans = self.mutated(report({PRICE: [verdict]}), UNIT + "Design/OrderTests.cs")

                self.assertEqual([f"**/{PRICE}{{0..6}}"] if again else [], spans)

    def test_mutates_again_what_a_test_gone_or_renamed_was_alone_to_kill(self):
        self.file(PRICE, "a < b;\n")
        main = report({PRICE: [mutant(covered=["old", "c"], killed=["old"])]})

        self.assertEqual([f"**/{PRICE}{{0..6}}"], self.mutated(main, UNIT + "Design/PriceTests.cs"))


class SelectCommandTest(unittest.TestCase):
    def test_reads_the_text_of_a_file_in_a_commit(self):
        self.assertIn("def select(", useful_tests.text_at("HEAD", "scripts/mutation/useful_tests.py"))
        self.assertIsNone(useful_tests.text_at("HEAD", "scripts/mutation/none.py"))

    def test_leaves_out_since_the_base_the_test_files_whose_documentation_alone_changed(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as name:
            folder = Path(name)
            for file, content in {"main": report({PRICE: [mutant(covered=["c"], killed=["c"])]}), "tests": listed("Design.PriceTests.c"),
                                  "config": {"stryker-config": {}}}.items():
                (folder / file).write_text(json.dumps(content))
            (folder / "changed").write_text(UNIT + "Design/Prices.cs\n" + PRICE + "\n")
            with unittest.mock.patch.object(useful_tests, "text_at", side_effect=lambda base, path: {"b1": "/// Old."}[base]), \
                    unittest.mock.patch.object(useful_tests, "text_of", return_value="/// New."), \
                    unittest.mock.patch.object(useful_tests, "select", return_value=set()) as select:
                useful_tests.main(["select", "--project", "Foundry.Domain", "--base", "b1", *(argument for option in ("main", "changed", "tests", "config")
                                   for argument in (f"--{option}", str(folder / option))),
                                   "--output", str(folder / "output"), "--selected", str(folder / "selected")])

            self.assertEqual([PRICE], select.call_args.args[1])

    def test_runs_nothing_when_the_changed_tests_decide_no_mutant_alone(self):
        with tempfile.TemporaryDirectory(dir=REPOSITORY) as name:
            folder = Path(name)
            tests = [{"ID": "a", "Class": "Foundry.UnitTest.Mutation.NewTests", "Method": "a"},
                     {"ID": "c", "Class": "Foundry.UnitTest.Mutation.OtherTests", "Method": "c"}]
            for file, content in {"main": report({PRICE: [mutant(covered=["a", "c"], killed=["c"])]}), "tests": tests,
                                  "config": {"stryker-config": {}}}.items():
                (folder / file).write_text(json.dumps(content))
            (folder / "changed").write_text(UNIT + "Mutation/NewTests.cs\n")
            with unittest.mock.patch.object(useful_tests, "select", return_value={"a"}):
                code = useful_tests.main(["select", "--project", "Foundry.Domain", *(argument for option in ("main", "changed", "tests", "config")
                                          for argument in (f"--{option}", str(folder / option))),
                                          "--output", str(folder / "output"), "--selected", str(folder / "selected")])

            self.assertEqual(useful_tests.NOTHING_TO_RUN, code)
            self.assertFalse((folder / "output").exists())


class OwnedSurvivorsTest(unittest.TestCase):
    def statuses(self, before, now, *changed):
        left = useful_tests.owned(report({PRICE: [now]}), report({PRICE: [before]}), changed)
        return [each["status"] for each in left["files"][PRICE]["mutants"]]

    def test_leaves_out_a_survivor_that_main_already_has(self):
        self.assertEqual(["Ignored"], self.statuses(mutant("Survived"), mutant("Survived")))
        self.assertEqual(["Ignored"], self.statuses(mutant("NoCoverage"), mutant("Survived")))

    def test_keeps_a_kill_that_the_change_lost_or_gained(self):
        self.assertEqual(["Survived"], self.statuses(mutant("Killed"), mutant("Survived")))
        self.assertEqual(["Killed"], self.statuses(mutant("Survived"), mutant("Killed")))

    def test_keeps_every_survivor_of_a_changed_file(self):
        self.assertEqual(["Survived"], self.statuses(mutant("Survived"), mutant("Survived"), PRICE))


class ConfigurationTest(unittest.TestCase):
    def test_names_the_mutants_to_test_and_leaves_every_one_when_there_is_no_limit(self):
        tests, config = listed("Design.OrderTests.a"), {"stryker-config": {}}

        limited = useful_tests.configuration(config, useful_tests.names_of(tests, {"a"}), ["**/Order.cs"])

        self.assertEqual(["**/Order.cs"], limited["stryker-config"]["mutate"])
        self.assertNotIn("mutate", useful_tests.configuration(config, useful_tests.names_of(tests, {"a"}))["stryker-config"])

    def test_names_each_method_once_in_the_filter_and_keeps_the_other_settings(self):
        tests = listed("Design.OrderTests.a") + [{"ID": "a2", "Class": "Foundry.UnitTest.Design.OrderTests", "Method": "a"}]

        config = useful_tests.configuration({"stryker-config": {"test-runner": "mtp"}}, useful_tests.names_of(tests, {"a", "a2"}))

        self.assertEqual({"stryker-config": {"test-runner": "mtp",
                                             "test-case-filter": "FullyQualifiedName~Foundry.UnitTest.Design.OrderTests.a"}}, config)


class StepWordsTest(unittest.TestCase):
    def test_reads_the_longest_text_of_a_pattern(self):
        for attribute, words in {
            '(@"^le dernier algorithme listé est « ([^»]+) » en version (\\d+)$")': "le dernier algorithme listé est «",
            '("^une passe du catalogue le " + Day + " à " + Time + "$")': "une passe du catalogue le",
            '(@"^le lot refunds\\.create porte (\\d+) appels?$")': "le lot refunds.create porte",
            '(@"l\'espace « {word} » est opérationnel")': "» est opérationnel",
            '(@"^(oui|non)$")': "",
            '("^une lecture faite (à " + Time + ")$")': "une lecture faite",
        }.items():
            with self.subTest(attribute):
                self.assertEqual(words, useful_tests.words_of(attribute))

    def test_matches_a_plain_pattern_as_the_test_runner_does(self):
        step = useful_tests.binding('(@"^le (contrat|lot) « ([^»]+) » est lu$")')

        self.assertTrue(step.search("le lot « été » est lu"))
        self.assertFalse(step.search("le lot « été » est lu deux fois"))

    def test_reads_an_outline_with_the_values_of_its_table(self):
        feature = "Quand Léa lit\nAlors le contrat <nom> est <issue>\nExemples:\n  | nom | issue |\n  | Orders | lu |\n  | Ledger | refusé |\n"

        self.assertEqual({"Léa lit", "le contrat Orders est lu", "le contrat Ledger est refusé", ""}, useful_tests.steps_of(feature))


class DoubtTest(unittest.TestCase):
    """A mutant of an unchanged file is tested again because a changed test covers it, perhaps without its killer."""
    EXISTING = {"a", "b", "c"}

    def left_out(self, main, run, ran, changed=()):
        found = useful_tests.doubts(report({PRICE: [run]}), report({PRICE: [main]}), list(changed), ran, self.EXISTING)
        return next(iter(found.values()), set())

    def test_doubts_a_survivor_whose_killers_did_not_all_run(self):
        self.assertEqual({"c"}, self.left_out(mutant(killed=["b", "c"]), mutant("Survived"), {"a", "b"}))

    def test_doubts_a_survivor_that_timed_out_with_a_test_left_out(self):
        self.assertEqual({"b"}, self.left_out(mutant("Timeout", covered=["a", "b"]), mutant("Survived"), {"a"}))

    def test_believes_a_survivor_whose_killers_all_ran(self):
        self.assertEqual(set(), self.left_out(mutant(killed=["b", "c"]), mutant("Survived"), {"a", "b", "c"}))

    def test_believes_a_survivor_whose_killer_no_longer_exists(self):
        self.assertEqual(set(), self.left_out(mutant(killed=["gone"]), mutant("Survived"), {"a"}))

    def test_believes_the_verdict_of_a_changed_file(self):
        self.assertEqual(set(), self.left_out(mutant(killed=["c"]), mutant("Survived"), {"a"}, [PRICE]))

    def test_doubts_a_survivor_of_a_file_missing_from_the_report_of_main(self):
        found = useful_tests.doubts(report({PRICE: [mutant("Survived")]}), report({}), [], {"a"}, self.EXISTING)
        self.assertEqual([{"b", "c"}], list(found.values()))

    def test_doubts_a_survivor_of_a_new_file_that_the_tests_around_it_may_kill(self):
        found = useful_tests.doubts(report({PRICE: [mutant("Survived")]}), report({}), [PRICE], {"a"}, self.EXISTING, lambda path: {"a", "b", "gone"})
        self.assertEqual([{"b"}], list(found.values()))

    def test_believes_a_kill(self):
        self.assertEqual(set(), self.left_out(mutant(killed=["c"]), mutant("Killed"), {"a"}))

    def test_the_second_run_only_adds_what_it_detects(self):
        first = report({PRICE: [mutant("Survived", covered=["a"]), mutant("Survived", replacement=">"), mutant("Killed", replacement="==")]})
        second = report({PRICE: [mutant("Killed"), mutant("Survived", replacement=">"), mutant("Survived", replacement="==")]})

        confirmed = next(iter(useful_tests.confirm(first, second)["files"].values()))

        self.assertEqual(["Killed", "Survived", "Killed"], [each["status"] for each in confirmed["mutants"]])

    def test_a_first_run_without_any_mapped_test_stays_as_it_is(self):
        first = report({PRICE: [mutant("Survived")]})

        self.assertEqual(first, useful_tests.confirm(first, report({PRICE: [mutant("Killed", covered=["a"])]})))


if __name__ == "__main__":
    unittest.main()
