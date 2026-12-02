package io.github.qa.foundry.domain.proposal;

/** What was submitted for a decision: the item's key and its provenance. */
record ProposedItem(ReviewItemKey key, Provenance provenance) {
   boolean isIdentifiedBy(ReviewItemKey other) {
      return key.equals(other);
   }

   boolean sharesKeyWith(ProposedItem other) {
      return key.equals(other.key);
   }

   void describeTo(ProposalDescription description, Decision decision) {
      description.item(key, provenance, decision);
   }
}
