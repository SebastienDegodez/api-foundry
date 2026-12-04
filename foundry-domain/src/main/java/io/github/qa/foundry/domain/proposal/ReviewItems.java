package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The review items of one proposal, in submission order; their keys are unique
 * (P-I3).
 */
final class ReviewItems {
   private final List<ReviewItem> items;

   ReviewItems(List<ReviewItem> items) {
      items.stream().filter(item -> occurrences(items, item) > 1).findFirst().ifPresent(duplicate -> {
         throw duplicate.duplicateRefusal();
      });
      this.items = List.copyOf(items);
   }

   private static long occurrences(List<ReviewItem> items, ReviewItem item) {
      return items.stream().filter(other -> other.sharesKeyWith(item)).count();
   }

   void decide(ReviewItemKey key, Decision decision) {
      item(key).decide(decision);
   }

   DecisionReason reasonFor(ReviewItemKey key, Correction correction) {
      return item(key).reasonFor(correction);
   }

   void requireTraced(ReviewItemKey key, CorrectedPath path) {
      item(key).requireTraced(path);
   }

   void correct(ReviewItemKey key, Correction correction) {
      item(key).correct(correction);
   }

   private ReviewItem item(ReviewItemKey key) {
      return items.stream().filter(item -> item.isIdentifiedBy(key)).findFirst()
            .orElseThrow(() -> new ReviewItemNotFound(key));
   }

   /**
    * The team's rule accepts every pending item it accepts, in submission order
    * (E4.3).
    */
   List<ItemVerdict> acceptAutomatically(AcceptanceRule rule) {
      return items.stream().filter(item -> item.isAcceptedBy(rule)).map(item -> item.acceptAutomatically(rule))
            .toList();
   }

   void requireAutomaticallyAccepted(ReviewItemKey key) {
      item(key).requireAutomaticallyAccepted();
   }

   void cancelAutomaticAcceptance(ReviewItemKey key) {
      item(key).cancelAutomaticAcceptance();
   }

   /** The keys of the rejected items, in submission order. */
   List<ReviewItemKey> rejected() {
      return items.stream().filter(ReviewItem::isRejected).map(ReviewItem::key).toList();
   }

   int pendingCount() {
      return (int) items.stream().filter(ReviewItem::isPending).count();
   }

   void describeTo(ProposalDescription description) {
      items.forEach(item -> item.describeTo(description));
      description.pending(pendingCount());
   }
}
