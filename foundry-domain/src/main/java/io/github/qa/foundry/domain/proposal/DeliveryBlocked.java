package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * Refusal of an approval while a check of E1.10 fails (P-I5). Carries the
 * failed checks and their findings.
 */
public final class DeliveryBlocked extends RuntimeException {
   private final List<CheckResult> failed;

   public DeliveryBlocked(List<CheckResult> failed) {
      super("DeliveryBlocked");
      this.failed = List.copyOf(failed);
   }

   public List<CheckResult> failed() {
      return failed;
   }
}
