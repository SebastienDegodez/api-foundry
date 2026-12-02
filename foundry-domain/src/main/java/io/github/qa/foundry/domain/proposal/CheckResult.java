package io.github.qa.foundry.domain.proposal;

import java.util.List;

/** The result of one check of E1.10: the check and what it found. */
public record CheckResult(DeliveryCheck check, List<CheckFinding> findings) {
   public CheckResult {
      findings = List.copyOf(findings);
   }

   /** A check that found nothing. */
   public static CheckResult passed(DeliveryCheck check) {
      return new CheckResult(check, List.of());
   }

   /**
    * Failed when one finding fails, flagged when its findings only flag, passed
    * when it found nothing.
    */
   public CheckOutcome outcome() {
      if (findings.stream().anyMatch(finding -> finding.reason().fails())) {
         return CheckOutcome.FAILED;
      }
      if (findings.isEmpty()) {
         return CheckOutcome.PASSED;
      }
      return CheckOutcome.FLAGGED;
   }

   boolean failed() {
      return outcome() == CheckOutcome.FAILED;
   }
}
