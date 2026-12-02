package io.github.qa.foundry.domain.proposal;

import java.util.Objects;

/**
 * What a person writes in place of one value of a review item (E5.1): the path
 * of the value in the example ({@code request.body.price}) and the new value as
 * JSON text ({@code 0.10}).
 */
public record Correction(String path, String value) {
   static final String REVIEWER_ORIGIN = "reviewer";

   public Correction {
      Objects.requireNonNull(value, "value");
      if (path == null || path.isBlank()) {
         throw new IllegalArgumentException("A correction names the path of the value it replaces");
      }
   }

   /**
    * The value this correction replaces, as its origin becomes the reviewer; any
    * other value as it is.
    */
   ValueProvenance applyTo(ValueProvenance traced) {
      if (!traced.path().equals(path)) {
         return traced;
      }
      return new ValueProvenance(path, value, REVIEWER_ORIGIN);
   }

   /**
    * The reason the journal keeps: the path, the value it replaces and the new one
    * ({@code request.body.price: 0.01 → 0.10}); refused when the item does not
    * trace that path.
    */
   DecisionReason reasonFrom(ItemValues traced) {
      return traced.values().stream().filter(candidate -> candidate.path().equals(path)).findFirst()
            .map(previous -> new DecisionReason(path + ": " + previous.value() + " → " + value))
            .orElseThrow(() -> new CorrectedValueNotTraced(path));
   }
}
