package io.github.qa.foundry.domain.proposal;

/**
 * An item of a proposal under human decision (E1.5): what was proposed, and its
 * decision, pending until a person decides.
 */
public final class ReviewItem {
   private final ProposedItem proposed;
   private Decision decision = Decision.PENDING;

   private ReviewItem(ProposedItem proposed) {
      this.proposed = proposed;
   }

   /** A submitted item, awaiting a decision. */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance) {
      return new ReviewItem(new ProposedItem(key, provenance));
   }

   /** A submitted change of that severity, awaiting a decision (E1.20). */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance, Severity severity) {
      return pending(key, provenance);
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

   void accept() {
      decision = Decision.ACCEPTED;
   }

   boolean isPending() {
      return decision == Decision.PENDING;
   }

   void describeTo(ProposalDescription description) {
      proposed.describeTo(description, decision);
   }
}
