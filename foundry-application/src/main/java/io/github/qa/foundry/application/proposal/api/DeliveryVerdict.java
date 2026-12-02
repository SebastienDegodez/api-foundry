package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.CheckResult;
import java.util.List;
import java.util.Locale;

/**
 * Published read model: whether a proposal may leave Foundry, and the verdict
 * of each check of E1.10 in catalogue order. Evolution rule: additions only; a
 * reader ignores the checks it does not know.
 */
public record DeliveryVerdict(boolean deliverable, List<CheckVerdict> checks) {
   public DeliveryVerdict {
      checks = List.copyOf(checks);
   }

   /** The verdict of a check report, in plain records. */
   public static DeliveryVerdict of(CheckReport report) {
      return new DeliveryVerdict(report.deliverable(),
            report.results().stream().map(DeliveryVerdict::verdict).toList());
   }

   private static CheckVerdict verdict(CheckResult result) {
      return new CheckVerdict(result.check().code(), result.outcome().name().toLowerCase(Locale.ROOT),
            result.findings().stream()
                  .map(finding -> new CheckIssue(finding.reason().code(), finding.path(), finding.detail())).toList());
   }
}
