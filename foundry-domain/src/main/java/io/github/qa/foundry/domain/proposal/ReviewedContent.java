package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The content of a proposal under review: the items a person decides on and
 * what is delivered once every item is decided (P-I1, P-I2), and the notices of
 * its producer.
 */
final class ReviewedContent {
   private final ReviewItems items;
   private final Delivery delivery;
   private final List<Notice> notices;

   ReviewedContent(ReviewItems items, Delivery delivery, List<Notice> notices) {
      this.items = items;
      this.delivery = delivery;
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
      delivery.approve();
   }

   ApprovedSnapshot approvedSnapshot() {
      return delivery.approvedSnapshot();
   }

   void describeTo(ProposalDescription description) {
      delivery.describeTo(description);
      items.describeTo(description);
      notices.forEach(description::notice);
   }
}
