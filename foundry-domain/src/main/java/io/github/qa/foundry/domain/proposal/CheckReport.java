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

   /**
    * This report, its no-secret check having also read the whole text of the
    * candidate's contract: for a contract Foundry wrote itself, all of whose text
    * leaves. A contract a person wrote (one examples are designed from, one a
    * correction changes) is never read whole: its own example tokens are not
    * Foundry's to judge.
    */
   public CheckReport readingItsContract() {
      List<CheckFinding> found = candidate.contract().map(ContentChecks::secretsIn).orElse(List.of());
      return new CheckReport(candidate, new CheckResults(results.asList().stream()
            .map(result -> result.check() == DeliveryCheck.NO_SECRET ? result.adding(found) : result).toList()));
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
