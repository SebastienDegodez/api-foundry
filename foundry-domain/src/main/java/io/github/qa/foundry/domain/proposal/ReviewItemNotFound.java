package io.github.qa.foundry.domain.proposal;

/** Refusal of a decision on an item the proposal does not hold (P-I3). */
public final class ReviewItemNotFound extends RuntimeException {
   private final ReviewItemKey key;

   public ReviewItemNotFound(ReviewItemKey key) {
      super("ReviewItemNotFound");
      this.key = key;
   }

   public ReviewItemKey key() {
      return key;
   }
}
