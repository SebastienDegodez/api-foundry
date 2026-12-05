#!/usr/bin/env python3
"""Tests of steps2reqnroll.py: run with `python3 scripts/migration/test_steps2reqnroll.py`."""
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
        self.code = steps2reqnroll.render(self.name, self.steps, "Foundry.Application.Tests.Steps")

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
        if steps2reqnroll.is_regex(expression):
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


class CommandLine(unittest.TestCase):
    def test_writes_one_file_per_class(self):
        with tempfile.TemporaryDirectory() as out:
            steps2reqnroll.main(["--namespace", "Demo", "-o", out, str(TEAM_SPACE_STEPS)])
            self.assertTrue((Path(out) / "TeamSpaceSteps.cs").is_file())


if __name__ == "__main__":
    unittest.main()
