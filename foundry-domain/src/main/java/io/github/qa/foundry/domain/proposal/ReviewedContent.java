package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The content of a proposal under review: the items a person decides on, its
 * approval once every item is decided (P-I1, P-I2), and the notices of its
 * producer.
 */
final class ReviewedContent {
   private final ReviewItems items;
   private final Approval approval;
   private final List<Notice> notices;

   ReviewedContent(ReviewItems items, Approval approval, List<Notice> notices) {
      this.items = items;
      this.approval = approval;
      this.notices = List.copyOf(notices);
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
      notices.forEach(description::notice);
   }
}
