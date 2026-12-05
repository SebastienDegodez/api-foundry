import pathlib
import tempfile
import unittest

import closure


class ClosureTest(unittest.TestCase):
    def test_reaches_classes_transitively_and_tells_what_is_ported(self):
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            domain = root / "foundry-domain/src/main/java/io/github/qa/foundry/domain/design"
            domain.mkdir(parents=True)
            (domain / "Alpha.java").write_text("record Alpha(Beta beta) {} // Gamma")
            (domain / "Beta.java").write_text('record Beta(String text) { String s = "Delta"; }')
            (domain / "Gamma.java").write_text("record Gamma() {}")
            (domain / "Delta.java").write_text("record Delta() {}")
            ported = root / "dotnet/src/Foundry.Domain/Design"
            ported.mkdir(parents=True)
            (ported / "Beta.cs").write_text("")
            steps = root / "Steps.java"
            steps.write_text("class Steps { Alpha alpha; }")
            classes = closure.index(root)
            self.assertEqual({"Alpha", "Beta"}, closure.closure([steps], classes))
            self.assertIn("Beta", closure.ported(root))

    def test_a_comment_marker_in_a_literal_hides_no_code_and_a_quote_in_a_comment_none(self):
        text = (
            'String url = "http://x"; Alpha a;\n'
            "char q = '\"'; Beta b; char s = '\\\\'; Kappa k;\n"
            'String t = """\n  // "quoted" /* Gamma\n  """; Delta d;\n'
            "// it's \"Epsilon\"\n"
            "/* \" */ Zeta z; /* Eta */\n"
        )
        found = set(closure.IDENT.findall(closure.code(text)))
        self.assertTrue({"Alpha", "Beta", "Kappa", "Delta", "Zeta"} <= found, found)
        self.assertFalse({"Gamma", "Epsilon", "Eta"} & found, found)

    def test_a_name_held_by_several_files_follows_all_of_them_and_is_reported(self):
        with tempfile.TemporaryDirectory() as directory:
            root = pathlib.Path(directory)
            design = root / "foundry-domain/src/main/java/io/github/qa/foundry/domain/design"
            proposal = root / "foundry-application/src/main/java/io/github/qa/foundry/application/proposal"
            design.mkdir(parents=True)
            proposal.mkdir(parents=True)
            (design / "Shared.java").write_text("record Shared(Alpha alpha) {}")
            (proposal / "Shared.java").write_text("record Shared(Beta beta) {}")
            (design / "Alpha.java").write_text("record Alpha() {}")
            (design / "Beta.java").write_text("record Beta() {}")
            steps = root / "Steps.java"
            steps.write_text("class Steps { Shared shared; }")
            classes = closure.index(root)
            reached = closure.closure([steps], classes)
            self.assertEqual({"Shared", "Alpha", "Beta"}, reached)
            self.assertEqual(["Shared"], closure.ambiguous(reached, classes))


if __name__ == "__main__":
    unittest.main()
