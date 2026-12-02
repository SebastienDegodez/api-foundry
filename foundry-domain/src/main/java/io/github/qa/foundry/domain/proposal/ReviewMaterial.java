package io.github.qa.foundry.domain.proposal;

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

   int pendingCount() {
      return items.pendingCount();
   }

   void describeTo(ProposalDescription description) {
      reports.describeNotesTo(description);
      items.describeTo(description);
      reports.describeNoticesTo(description);
   }
}
