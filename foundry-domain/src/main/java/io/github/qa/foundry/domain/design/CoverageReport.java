package io.github.qa.foundry.domain.design;

/**
 * The coverage of one contract by its calls: its findings, the calls that
 * counted for it and what it did not list.
 */
public record CoverageReport(CoverageFindings findings, CoverageTotals totals) {
   public CoverageOmissions omissions() {
      return totals.omissions();
   }

   /** How many calls counted for the contract: none means no traffic observed. */
   public int calls() {
      return totals.calls();
   }
}
