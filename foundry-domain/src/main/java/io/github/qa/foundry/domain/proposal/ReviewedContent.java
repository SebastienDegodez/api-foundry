package io.github.qa.foundry.domain.proposal;

/**
 * The content of a proposal under review: the items a person decides on and its
 * approval once every item is decided (P-I1, P-I2).
 */
final class ReviewedContent {
   private final ReviewItems items;
   private final Approval approval;

   ReviewedContent(ReviewItems items, Approval approval) {
      this.items = items;
      this.approval = approval;
   }

   int pendingCount() {
      return items.pendingCount();
   }

   void accept(ReviewItemKey key) {
      items.accept(key);
   }

   void approve() {
      int pending = items.pendingCount();
      if (pending > 0) {
         throw new ApprovalRefused(pending);
      }
      approval.approve();
   }

   ApprovedSnapshot approvedSnapshot() {
      return approval.approvedSnapshot();
   }

   void describeTo(ProposalDescription description) {
      approval.describeTo(description);
      items.describeTo(description);
   }
}
