package io.github.qa.foundry.domain.proposal;

/** Refusal of a submission whose items repeat a key (P-I3). */
public final class DuplicateReviewItem extends RuntimeException {
   private final ReviewItemKey item;

   public DuplicateReviewItem(ReviewItemKey item) {
      super("DuplicateReviewItem");
      this.item = item;
   }

   public ReviewItemKey item() {
      return item;
   }
}
