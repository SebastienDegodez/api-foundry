package io.github.qa.foundry.domain.proposal;

/**
 * An item of a proposal under human decision (E1.5): its key, its provenance
 * and its decision, pending until a person decides.
 */
public final class ReviewItem {
   private final ReviewItemKey key;
   private final Provenance provenance;
   private Decision decision = Decision.PENDING;

   private ReviewItem(ReviewItemKey key, Provenance provenance) {
      this.key = key;
      this.provenance = provenance;
   }

   /** A submitted item, awaiting a decision. */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance) {
      return new ReviewItem(key, provenance);
   }

   public ReviewItemKey key() {
      return key;
   }

   public Provenance provenance() {
      return provenance;
   }

   void accept() {
      decision = Decision.ACCEPTED;
   }

   boolean isPending() {
      return decision == Decision.PENDING;
   }

   public Decision decision() {
      return decision;
   }
}
