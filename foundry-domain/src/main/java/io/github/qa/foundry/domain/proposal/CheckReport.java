package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The report of the checks of E1.10 on one {@link DeliveryCandidate}: one
 * result per check, in catalogue order. Only a candidate makes one
 * ({@link DeliveryCandidate#report}), always with the domain's own checks, and
 * an approval accepts only the report of the candidate it freezes (P-I5).
 */
public final class CheckReport {
   private final DeliveryCandidate candidate;
   private final CheckResults results;

   CheckReport(DeliveryCandidate candidate, CheckResults results) {
      if (!results.coverTheCatalogue()) {
         throw new IllegalArgumentException("A check report names every check once, in catalogue order: " + results);
      }
      this.candidate = candidate;
      this.results = results;
   }

   public List<CheckResult> results() {
      return results.asList();
   }

   /** The results whose check failed. */
   public List<CheckResult> failed() {
      return results.failed().asList();
   }

   /** Whether no check failed: flags do not block a delivery. */
   public boolean deliverable() {
      return results.failed().isEmpty();
   }

   /**
    * Refuses unless this is the report of that very candidate (a report of other
    * content proves nothing about it), then with {@link DeliveryBlocked} while a
    * check failed (P-I5).
    */
   void requireDeliverable(DeliveryCandidate checked) {
      if (candidate != checked) {
         throw new IllegalArgumentException("A check report answers for the candidate it was made from");
      }
      if (!deliverable()) {
         throw new DeliveryBlocked(results.failed());
      }
   }

   @Override
   public String toString() {
      return results.toString();
   }
}
