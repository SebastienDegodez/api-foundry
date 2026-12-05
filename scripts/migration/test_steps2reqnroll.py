#!/usr/bin/env python3
"""Tests of steps2reqnroll.py: run with `python3 -m unittest discover -s scripts/migration`."""
import contextlib
import io
import re
import sys
import tempfile
import unittest
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import steps2reqnroll  # noqa: E402

ROOT = HERE.parent.parent
TEAM_SPACE_STEPS = ROOT / "foundry-application/src/test/java/io/github/qa/foundry/application/feature/teamspace/TeamSpaceSteps.java"
TEAM_SPACE_FEATURE = ROOT / "foundry-application/src/test/resources/feature/team-space/team-space.feature"


class GenerateFromTheRealSteps(unittest.TestCase):
    def setUp(self):
        self.name, self.steps = steps2reqnroll.parse_steps(TEAM_SPACE_STEPS.read_text(encoding="utf-8"))
        self.code = steps2reqnroll.render(self.name, self.steps, "Foundry.UnitTest.TeamSpace")

    def test_one_binding_per_java_step(self):
        java_steps = re.findall(r"@(?:Given|When|Then)\(", TEAM_SPACE_STEPS.read_text(encoding="utf-8"))
        self.assertEqual(len(java_steps), len(self.steps))
        self.assertEqual(len(self.steps), self.code.count("throw new PendingStepException();"))

    def test_class_is_a_binding(self):
        self.assertEqual("TeamSpaceSteps", self.name)
        self.assertIn("[Binding]", self.code)
        self.assertIn("public sealed class TeamSpaceSteps", self.code)

    def test_regular_expressions_are_kept_unescaped(self):
        self.assertIn(r'[Given(@"^la graine (\d+) dans la configuration de « ([^»]+) »$")]', self.code)

    def test_cucumber_expressions_are_kept(self):
        self.assertIn('[Then(@"la génération est refusée")]', self.code)

    def test_method_names_are_pascal_case_and_parameters_are_typed(self):
        self.assertIn("public void ADictionaryInTeamSpace(string dictionary, string teamSpace)", self.code)
        self.assertIn("public void BothFileSetsAreIdenticalByteForByte()", self.code)

    def test_every_step_text_of_the_feature_matches_one_generated_expression(self):
        texts = [re.sub(r"^(Given|When|Then|And)\s+", "", line.strip())
                 for line in TEAM_SPACE_FEATURE.read_text(encoding="utf-8").splitlines()
                 if re.match(r"\s*(Given|When|Then|And)\s", line)]
        for text in texts:
            matching = [step for step in self.steps if self.matches(step.expression, text)]
            self.assertTrue(matching, "no generated step matches: " + text)

    @staticmethod
    def matches(expression, text):
        if expression.startswith("^") or expression.endswith("$"):
            return re.search(expression, text) is not None
        return expression == text


class GenerateFromSmallSources(unittest.TestCase):
    SOURCE = '''
        public class SmallSteps {
           // not a step: @Given("commented")
           @Given("^a (\\\\d+) \\"quoted\\" value$")
           public void aQuotedValue(int count) { }

           @When("{int} things are done")
           public void things_are_done(Integer count, final String params) { }

           @And("another thing")
           public void thing() { }

           @Then("a thing")
           public void thing(DataTable table) { }
        }
    '''

    def setUp(self):
        self.name, self.steps = steps2reqnroll.parse_steps(self.SOURCE)
        self.code = steps2reqnroll.render(self.name, self.steps, "Demo")

    def test_comments_are_no_steps(self):
        self.assertEqual(4, len(self.steps))

    def test_java_escapes_become_csharp_verbatim_literals(self):
        self.assertIn('[Given(@"^a (\\d+) ""quoted"" value$")]', self.code)

    def test_types_and_keyword_parameter_names(self):
        self.assertIn("public void ThingsAreDone(int count, string @params)", self.code)
        self.assertIn("Reqnroll.DataTable table", self.code)

    def test_overloaded_names_stay_unique(self):
        self.assertIn("public void Thing()", self.code)
        self.assertIn("public void Thing2(Reqnroll.DataTable table)", self.code)

    def test_and_binds_whatever_the_keyword(self):
        self.assertIn('[StepDefinition(@"another thing")]', self.code)


class StackedAnnotations(unittest.TestCase):
    def test_a_method_with_two_step_annotations_is_one_binding_with_two_attributes(self):
        source = '''
            public class StackedSteps {
               @Given("{word} a audité")
               @When("{word} audite")
               public void audit(String team) { }
            }
        '''
        name, steps = steps2reqnroll.parse_steps(source)
        code = steps2reqnroll.render(name, steps, "Demo")

        self.assertEqual(2, len(steps))
        self.assertEqual(1, code.count("public void Audit("))
        self.assertIn('[Given(@"^(\\S+) a audité$")]\n    [When(@"^(\\S+) audite$")]\n    public void Audit(string team)', code)

class CucumberExpressions(unittest.TestCase):
    def test_parameters_and_escapes_become_an_anchored_regular_expression(self):
        self.assertEqual(r"^Inès ouvre « (.*)»$", steps2reqnroll.reqnroll_expression("Inès ouvre « {}»"))
        self.assertEqual(r"^la version (\S+) est suggérée à la place de (\S+)$",
                         steps2reqnroll.reqnroll_expression("la version {word} est suggérée à la place de {word}"))
        self.assertEqual(r"^(-?\d+) things\.$", steps2reqnroll.reqnroll_expression("{int} things."))

    def test_optional_text_becomes_an_optional_group(self):
        regex = steps2reqnroll.reqnroll_expression("le Collector de {word} exporte {int} lecture(s) d'Eclair")
        self.assertEqual(r"^le Collector de (\S+) exporte (-?\d+) lecture(?:s)? d'Eclair$", regex)
        self.assertIsNotNone(re.search(regex, "le Collector de claims-team exporte 1 lecture d'Eclair"))
        self.assertIsNotNone(re.search(regex, "le Collector de claims-team exporte 1000 lectures d'Eclair"))
        self.assertEqual(r"^un délai de (?:1)? \(s\)$", steps2reqnroll.reqnroll_expression(r"un délai de (1) \(s\)"))

    def test_the_text_of_an_escaped_expression_still_matches(self):
        regex = steps2reqnroll.reqnroll_expression(r"retire l'opération GET \/orders\/\{orderId}")
        self.assertIsNotNone(re.search(regex, "retire l'opération GET /orders/{orderId}"))
        self.assertIsNone(re.search(regex, "retire l'opération GET /orders/x"))

    def test_regular_expressions_and_plain_texts_are_kept(self):
        self.assertEqual(r"^a (\d+) b$", steps2reqnroll.reqnroll_expression(r"^a (\d+) b$"))
        self.assertEqual("plain text.", steps2reqnroll.reqnroll_expression("plain text."))

    def test_a_rendered_binding_carries_the_regular_expression(self):
        code = steps2reqnroll.render("S", [steps2reqnroll.Step("Then", "x {word}", "x", [("string", "w")])], "Demo")
        self.assertIn(r'[Then(@"^x (\S+)$")]', code)


class CommandLine(unittest.TestCase):
    def test_writes_one_file_per_class(self):
        with tempfile.TemporaryDirectory() as out:
            code = steps2reqnroll.main(["--namespace", "Demo", "-o", out, str(TEAM_SPACE_STEPS)])
            self.assertEqual(0, code)
            self.assertTrue((Path(out) / "TeamSpaceSteps.cs").is_file())

    def test_refuses_to_overwrite_an_existing_file(self):
        with tempfile.TemporaryDirectory() as out:
            target = Path(out) / "TeamSpaceSteps.cs"
            target.write_text("// hand-written bodies", encoding="utf-8")
            with contextlib.redirect_stderr(io.StringIO()) as error:
                code = steps2reqnroll.main(["--namespace", "Demo", "-o", out, str(TEAM_SPACE_STEPS)])
            self.assertEqual(1, code)
            self.assertIn("--force", error.getvalue())
            self.assertEqual("// hand-written bodies", target.read_text(encoding="utf-8"))

    def test_force_overwrites_an_existing_file(self):
        with tempfile.TemporaryDirectory() as out:
            target = Path(out) / "TeamSpaceSteps.cs"
            target.write_text("// old", encoding="utf-8")
            code = steps2reqnroll.main(["--namespace", "Demo", "--force", "-o", out, str(TEAM_SPACE_STEPS)])
            self.assertEqual(0, code)
            self.assertIn("public sealed class TeamSpaceSteps", target.read_text(encoding="utf-8"))

    def test_refuses_before_writing_any_file_when_one_exists(self):
        with tempfile.TemporaryDirectory() as out:
            other = Path(out) / "Other.java"
            other.write_text("public class OtherSteps { @Given(\"x\") public void x() { } }", encoding="utf-8")
            (Path(out) / "OtherSteps.cs").write_text("// mine", encoding="utf-8")
            with contextlib.redirect_stderr(io.StringIO()):
                code = steps2reqnroll.main(["--namespace", "Demo", "-o", out, str(TEAM_SPACE_STEPS), str(other)])
            self.assertEqual(1, code)
            self.assertFalse((Path(out) / "TeamSpaceSteps.cs").exists())


class GeneratedCodeShape(unittest.TestCase):
    """The generated skeleton is compiled by whoever drops it in the test project; here its syntax shape is held."""

    def setUp(self):
        name, steps = steps2reqnroll.parse_steps(TEAM_SPACE_STEPS.read_text(encoding="utf-8"))
        self.code = steps2reqnroll.render(name, steps, "Foundry.UnitTest.TeamSpace")
        self.without_literals = re.sub(r'@"(?:[^"]|"")*"', '""', self.code)

    def test_braces_and_parentheses_are_balanced(self):
        for opening, closing in ("{}", "()", "[]"):
            self.assertEqual(self.without_literals.count(opening), self.without_literals.count(closing), opening)

    def test_every_attribute_is_followed_by_exactly_one_public_method(self):
        attributes = re.findall(r'^    \[(?:Given|When|Then|StepDefinition)\(""\)\]$', self.without_literals, re.M)
        methods = re.findall(r'^    public void \w+\([^)]*\)$', self.without_literals, re.M)
        self.assertEqual(len(attributes), len(methods))
        self.assertTrue(re.search(r'\[(?:Given|When|Then|StepDefinition)\(""\)\]\n    public void', self.without_literals))

    def test_file_scoped_namespace_and_usings_come_first(self):
        lines = [line for line in self.code.splitlines() if line and not line.startswith("//")]
        self.assertEqual(["using System.Diagnostics.CodeAnalysis;", "using Reqnroll;"], lines[:2])
        self.assertEqual("namespace Foundry.UnitTest.TeamSpace;", lines[2])


if __name__ == "__main__":
    unittest.main()
