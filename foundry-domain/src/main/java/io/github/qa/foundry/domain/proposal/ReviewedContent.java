package io.github.qa.foundry.domain.proposal;

/**
 * The content of a proposal under review: what a person reviews, its items, the
 * notes and notices of its producer, and its approval once every item is
 * decided (P-I1, P-I2).
 */
final class ReviewedContent {
   private final ReviewMaterial material;
   private final Approval approval;

   ReviewedContent(ReviewMaterial material, Approval approval) {
      this.material = material;
      this.approval = approval;
   }

   int pendingCount() {
      return material.pendingCount();
   }

   void accept(ReviewItemKey key) {
      material.accept(key);
   }

   void approve(CheckReport report) {
      int pending = material.pendingCount();
      if (pending > 0) {
         throw new ApprovalRefused(pending);
      }
      approval.approve(report);
   }

   DeliveryCandidate deliveryCandidate() {
      return approval.candidate();
   }

   void editPullRequestDescription(PullRequestText text) {
      approval.edit(text);
   }

   ApprovedSnapshot approvedSnapshot() {
      return approval.approvedSnapshot();
   }

   void describeTo(ProposalDescription description) {
      approval.describeTo(description);
      material.describeTo(description);
   }
}
