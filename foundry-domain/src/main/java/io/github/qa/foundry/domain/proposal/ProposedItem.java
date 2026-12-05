package io.github.qa.foundry.domain.proposal;

/** What was submitted for a decision: the item's key and its change. */
record ProposedItem(ReviewItemKey key, ProposedChange change) {
   boolean isIdentifiedBy(ReviewItemKey other) {
      return key.equals(other);
   }

   boolean sharesKeyWith(ProposedItem other) {
      return key.equals(other.key);
   }

   /**
    * The same item, one of its values corrected; refused when the item does not
    * trace that value (P-I8).
    */
   ProposedItem corrected(Correction correction) {
      return new ProposedItem(key, change.corrected(correction));
   }

   /** The reason the journal keeps for this correction of the item (P-I8). */
   DecisionReason reasonFor(Correction correction) {
      return correction.reasonFrom(change.provenance().traced());
   }

   /**
    * Refused with {@link CorrectedValueNotTraced} when the item traces no value at
    * that path.
    */
   void requireTraced(CorrectedPath path) {
      path.tracedIn(change.provenance().traced());
   }

   void describeTo(ProposalDescription description, Decision decision) {
      description.item(key, change.provenance(), decision);
      description.change(key, change.severity());
   }

   void recordTo(ProposalRecording recording, Decision decision) {
      recording.item(key, change.provenance(), change.severity(), decision);
   }
}
