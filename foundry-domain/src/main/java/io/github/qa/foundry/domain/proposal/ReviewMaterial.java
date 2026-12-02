package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What a person reviews before approving: the items to decide on and what the
 * producer reports alongside them, its notes and notices, which take no
 * decision.
 */
final class ReviewMaterial {
   private final ReviewItems items;
   private final ProducerReports reports;

   ReviewMaterial(ReviewItems items, ProducerReports reports) {
      this.items = items;
      this.reports = reports;
   }

   void decide(ReviewItemKey key, Decision decision) {
      items.decide(key, decision);
   }

   Verdict correct(ReviewItemKey key, Correction correction) {
      return items.correct(key, correction);
   }

   List<ReviewItemKey> rejected() {
      return items.rejected();
   }

   int pendingCount() {
      return items.pendingCount();
   }

   void describeTo(ProposalDescription description) {
      reports.describeNotesTo(description);
      items.describeTo(description);
      reports.describeNoticesTo(description);
   }
}
