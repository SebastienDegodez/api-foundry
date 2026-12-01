package io.github.qa.foundry.domain.proposal;

/** Refusal of a decision on an item the proposal does not hold (P-I3). */
public final class ReviewItemNotFound extends RuntimeException {
   private final ReviewItemKey item;

   public ReviewItemNotFound(ReviewItemKey item) {
      super("ReviewItemNotFound");
      this.item = item;
   }

   public ReviewItemKey item() {
      return item;
   }
}
