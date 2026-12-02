package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * One result per check of E1.10, in catalogue order: a report that leaves a
 * check out, repeats one or changes their order is refused.
 */
public record CheckReport(List<CheckResult> results) {
   private static final List<DeliveryCheck> CATALOGUE = List.of(DeliveryCheck.values());

   public CheckReport {
      results = List.copyOf(results);
      if (!results.stream().map(CheckResult::check).toList().equals(CATALOGUE)) {
         throw new IllegalArgumentException("A check report names every check once, in catalogue order: " + results);
      }
   }

   /** The results whose check failed. */
   public List<CheckResult> failed() {
      return results.stream().filter(CheckResult::failed).toList();
   }

   /** Whether no check failed: flags do not block a delivery. */
   public boolean deliverable() {
      return failed().isEmpty();
   }

   /** Refuses with {@link DeliveryBlocked} while a check failed (P-I5). */
   void requireDeliverable() {
      if (!deliverable()) {
         throw new DeliveryBlocked(failed());
      }
   }
}
