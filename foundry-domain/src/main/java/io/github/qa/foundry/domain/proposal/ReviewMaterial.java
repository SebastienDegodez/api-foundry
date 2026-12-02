package io.github.qa.foundry.domain.proposal;

/**
 * What a person reviews before approving: the items to decide on and the notes
 * the producer reports about the proposal as a whole, which take no decision.
 */
final class ReviewMaterial {
   private final ReviewItems items;
   private final ProposalNotes notes;

   ReviewMaterial(ReviewItems items, ProposalNotes notes) {
      this.items = items;
      this.notes = notes;
   }

   void accept(ReviewItemKey key) {
      items.accept(key);
   }

   int pendingCount() {
      return items.pendingCount();
   }

   void describeTo(ProposalDescription description) {
      notes.describeTo(description);
      items.describeTo(description);
   }
}
