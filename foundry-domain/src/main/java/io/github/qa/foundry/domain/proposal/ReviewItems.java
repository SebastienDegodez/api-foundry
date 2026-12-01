package io.github.qa.foundry.domain.proposal;

import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.stream.Stream;

/**
 * The review items of one proposal, in submission order; their keys are unique
 * (P-I3).
 */
final class ReviewItems {
   private final List<ReviewItem> items;

   ReviewItems(List<ReviewItem> items) {
      Set<ReviewItemKey> keys = new HashSet<>();
      items.stream().map(ReviewItem::key).filter(key -> !keys.add(key)).findFirst().ifPresent(key -> {
         throw new DuplicateReviewItem(key);
      });
      this.items = List.copyOf(items);
   }

   void accept(ReviewItemKey key) {
      items.stream().filter(item -> item.key().equals(key)).findFirst().orElseThrow(() -> new ReviewItemNotFound(key))
            .accept();
   }

   int pendingCount() {
      return (int) items.stream().filter(ReviewItem::isPending).count();
   }

   Stream<ReviewItem> stream() {
      return items.stream();
   }
}
