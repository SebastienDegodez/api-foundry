package io.github.qa.foundry.domain.contract;

import java.util.Set;

/** The traits of one operation (E1.18), a first-class collection. */
public record OperationTraits(Set<OperationTrait> values) {
   public OperationTraits {
      values = Set.copyOf(values);
   }

   public static OperationTraits none() {
      return new OperationTraits(Set.of());
   }

   public boolean has(OperationTrait trait) {
      return values.contains(trait);
   }
}
