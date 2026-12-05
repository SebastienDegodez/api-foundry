import os
import shutil
import subprocess
import tempfile
import unittest

import layout

HERE = os.path.dirname(os.path.abspath(__file__))
FIXTURE = os.path.join(HERE, "testdata", "layout")
D = "dotnet/src/Foundry.Domain/"
A = "dotnet/src/Foundry.Application/"


def git(cwd, *args):
    subprocess.run(["git", "-c", "user.email=t@t", "-c", "user.name=t", *args], cwd=cwd, check=True, capture_output=True)


class LayoutTest(unittest.TestCase):
    def setUp(self):
        self.root = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, self.root)
        shutil.copytree(FIXTURE, self.root, dirs_exist_ok=True)
        git(self.root, "init", "-q")
        git(self.root, "add", "-A")
        git(self.root, "commit", "-q", "-m", "fixture")

    def plan(self, overrides=None):
        return {it.name: it for it in layout.build_plan(self.root, "dotnet/src", overrides)}

    def target(self, name, overrides=None):
        return self.plan(overrides)[name].target

    def test_domain_root_keeps_aggregate_id_repository_and_policy(self):
        for name in ("Order.cs", "OrderId.cs", "IOrderRepository.cs", "IDiscountPolicy.cs"):
            self.assertEqual("", self.target(name), name)

    def test_domain_subfolders(self):
        expected = {
            "OrderLine.cs": "Entities", "Lines.cs": "ValueObjects", "Money.cs": "ValueObjects",
            "SkuId.cs": "ValueObjects", "Currency.cs": "ValueObjects", "OrderRefusedException.cs": "Exceptions",
            "PriceCalculator.cs": "Services", "Rounding.cs": "Services", "Basket.cs": "Services",
        }
        plan = self.plan()
        for name, target in expected.items():
            self.assertEqual(target, plan[name].target, name)

    def test_markers_are_ignored(self):
        self.assertNotIn("AssemblyMarker.cs", self.plan())
        self.assertNotIn("IApplicationMarker.cs", self.plan())

    def test_application_use_case_folders(self):
        plan = self.plan()
        self.assertEqual("PayInvoice", plan["PayInvoiceUseCase.cs"].target)
        self.assertEqual("PayInvoice", plan["PayInvoiceCommand.cs"].target)
        self.assertEqual("PayInvoice", plan["ReceiptViewModel.cs"].target)
        self.assertEqual("ListInvoices", plan["ListInvoicesUseCase.cs"].target)

    def test_application_shared_items_stay_at_root(self):
        plan = self.plan()
        for name in ("SummaryViewModel.cs", "IInvoices.cs", "InvoiceMissingException.cs", "InvoiceNumbers.cs"):
            self.assertEqual("", plan[name].target, name)

    def test_application_shared_folder_applies_same_rule(self):
        plan = self.plan()
        self.assertEqual("ShowReport", plan["ShowReportUseCase.cs"].target)
        self.assertEqual("ShowReport", plan["ReportViewModel.cs"].target)
        self.assertEqual("", plan["IReports.cs"].target)
        self.assertEqual(f"{A}Shared/Reporting/ShowReport", plan["ShowReportUseCase.cs"].target_dir())

    def test_override_wins_and_is_listed_as_such(self):
        path = os.path.join(self.root, "overrides.txt")
        with open(path, "w") as handle:
            handle.write(f"# comment\n{D}Order/SkuId.cs -> .  # trailing comment\n{D}Order/Lines.cs -> Entities\n")
        plan = self.plan(path)
        self.assertEqual("", plan["SkuId.cs"].target)
        self.assertEqual("Entities", plan["Lines.cs"].target)
        self.assertIn("override", plan["Lines.cs"].reason)

    def test_bad_override_line_is_refused(self):
        path = os.path.join(self.root, "overrides.txt")
        with open(path, "w") as handle:
            handle.write("nonsense\n")
        with self.assertRaises(SystemExit):
            layout.load_overrides(path)

    def test_apply_moves_with_git_and_is_idempotent(self):
        before = layout.build_plan(self.root, "dotnet/src")
        moved = layout.apply(self.root, before)
        self.assertGreater(moved, 0)
        self.assertTrue(os.path.exists(os.path.join(self.root, D, "Order/Entities/OrderLine.cs")))
        self.assertTrue(os.path.exists(os.path.join(self.root, A, "Billing/PayInvoice/PayInvoiceUseCase.cs")))
        self.assertTrue(os.path.exists(os.path.join(self.root, D, "Order/Order.cs")))
        status = subprocess.run(["git", "status", "--porcelain"], cwd=self.root, capture_output=True, text=True).stdout
        self.assertNotIn("??", status)
        self.assertTrue(all(line.startswith("R") for line in status.splitlines()), status)
        again = layout.build_plan(self.root, "dotnet/src")
        self.assertEqual([], layout.moves(again))
        self.assertEqual(0, layout.apply(self.root, again))

    def test_override_survives_the_move(self):
        path = os.path.join(self.root, "overrides.txt")
        with open(path, "w") as handle:
            handle.write(f"{D}Order/Lines.cs -> Entities\n")
        layout.apply(self.root, layout.build_plan(self.root, "dotnet/src", path))
        self.assertEqual([], layout.moves(layout.build_plan(self.root, "dotnet/src", path)))

    def test_cli_dry_run_prints_table_and_changes_nothing(self):
        result = subprocess.run(
            ["python3", os.path.join(HERE, "layout.py"), "--repo", self.root, "--overrides", "/nonexistent"],
            capture_output=True, text=True, check=True)
        self.assertIn("OrderLine.cs", result.stdout)
        self.assertTrue(os.path.exists(os.path.join(self.root, D, "Order/OrderLine.cs")))

    def test_markdown_lists_low_confidence_section(self):
        text = layout.render_markdown(layout.build_plan(self.root, "dotnet/src"))
        self.assertIn("## Foundry.Domain / Order", text)
        self.assertIn("## Summary", text)


if __name__ == "__main__":
    unittest.main()
