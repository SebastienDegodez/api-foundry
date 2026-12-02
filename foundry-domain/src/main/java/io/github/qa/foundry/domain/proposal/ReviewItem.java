package io.github.qa.foundry.domain.proposal;

/**
 * An item of a proposal under human decision (E1.5): what was proposed, and its
 * decision, pending until a person decides.
 */
public final class ReviewItem {
   private ProposedItem proposed;
   private Decision decision = Decision.PENDING;

   private ReviewItem(ProposedItem proposed) {
      this.proposed = proposed;
   }

   /** A submitted item, awaiting a decision. */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance) {
      return pending(key, provenance, Severity.COMPATIBLE);
   }

   /** A submitted change of that severity, awaiting a decision (E1.20). */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance, Severity severity) {
      return new ReviewItem(new ProposedItem(key, new ProposedChange(provenance, severity)));
   }

   boolean isIdentifiedBy(ReviewItemKey key) {
      return proposed.isIdentifiedBy(key);
   }

   boolean sharesKeyWith(ReviewItem other) {
      return proposed.sharesKeyWith(other.proposed);
   }

   DuplicateReviewItem duplicateRefusal() {
      return new DuplicateReviewItem(proposed.key());
   }

   void decide(Decision decision) {
      this.decision = decision;
   }

   /**
    * The reason the journal keeps for a correction of the item (E5.1); refused
    * when the item does not trace that value.
    */
   DecisionReason reasonFor(Correction correction) {
      return proposed.reasonFor(correction);
   }

   void requireTraced(CorrectedPath path) {
      proposed.requireTraced(path);
   }

   /**
    * A person corrects one value of the item: the item awaits a decision again
    * (P-I8, E5.1).
    */
   void correct(Correction correction) {
      proposed = proposed.corrected(correction);
      decision = VerdictKind.CORRECTED.itemDecision();
   }

   boolean isRejected() {
      return decision == Decision.REJECTED;
   }

   ReviewItemKey key() {
      return proposed.key();
   }

   boolean isPending() {
      return decision == Decision.PENDING;
   }

   void describeTo(ProposalDescription description) {
      proposed.describeTo(description, decision);
   }
}
