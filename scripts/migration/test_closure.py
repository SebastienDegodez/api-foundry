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


if __name__ == "__main__":
    unittest.main()
