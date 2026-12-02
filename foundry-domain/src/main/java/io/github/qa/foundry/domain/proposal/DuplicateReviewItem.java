package io.github.qa.foundry.domain.proposal;

/** Refusal of a submission whose items repeat a key (P-I3). */
public final class DuplicateReviewItem extends RuntimeException {
   private final ReviewItemKey key;

   public DuplicateReviewItem(ReviewItemKey key) {
      super("DuplicateReviewItem");
      this.key = key;
   }

   public ReviewItemKey key() {
      return key;
   }
}
