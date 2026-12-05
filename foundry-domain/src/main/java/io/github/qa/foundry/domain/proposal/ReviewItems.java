package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.function.Function;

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
    * (E4.3): each verdict is recorded before its item changes, so a verdict that
    * could not be recorded leaves that item, and the ones after it, pending.
    */
   List<ProposalItemDecided> acceptAutomatically(AcceptanceRule rule,
         Function<ItemVerdict, ProposalItemDecided> record) {
      return items.stream().filter(item -> item.isAcceptedBy(rule))
            .map(item -> acceptedOnceRecorded(item, record.apply(item.automaticVerdict(rule)))).toList();
   }

   private static ProposalItemDecided acceptedOnceRecorded(ReviewItem item, ProposalItemDecided recorded) {
      item.acceptAutomatically();
      return recorded;
   }

   void requireAutomaticallyAccepted(ReviewItemKey key) {
      item(key).requireAutomaticallyAccepted();
   }

   void cancelAutomaticAcceptance(ReviewItemKey key) {
      item(key).cancelAutomaticAcceptance();
   }

   void withdraw(ReviewItemKey key) {
      item(key).withdraw();
   }

   /** The keys of the withdrawn items, in submission order. */
   List<ReviewItemKey> withdrawn() {
      return items.stream().filter(ReviewItem::isWithdrawn).map(ReviewItem::key).toList();
   }

   /** The keys of the rejected items, in submission order. */
   List<ReviewItemKey> rejected() {
      return items.stream().filter(ReviewItem::isRejected).map(ReviewItem::key).toList();
   }

   /**
    * Whether it holds items and the team's rule accepted every one, none withdrawn
    * nor decided by a person (E4.3).
    */
   boolean allAutomaticallyAccepted() {
      return !items.isEmpty() && items.stream().allMatch(ReviewItem::isAutomaticallyAccepted);
   }

   /**
    * The keys of the items whose example the snapshot frozen at approval holds:
    * every item not rejected, a withdrawn one included (P-I2), in submission
    * order.
    */
   List<ReviewItemKey> delivered() {
      return items.stream().filter(item -> !item.isRejected()).map(ReviewItem::key).toList();
   }

   /** The keys of every item, in submission order. */
   List<ReviewItemKey> keys() {
      return items.stream().map(ReviewItem::key).toList();
   }

   int pendingCount() {
      return (int) items.stream().filter(ReviewItem::isPending).count();
   }

   void describeTo(ProposalDescription description) {
      items.forEach(item -> item.describeTo(description));
      description.pending(pendingCount());
   }

   void recordTo(ProposalRecording recording) {
      items.forEach(item -> item.recordTo(recording));
   }
}
