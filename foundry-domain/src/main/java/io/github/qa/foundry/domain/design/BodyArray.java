package io.github.qa.foundry.domain.design;

import java.util.List;

/** An observed JSON array: its elements, in their order. */
record BodyArray(List<BodyValue> elements) implements BodyValue {
   BodyArray {
      elements = List.copyOf(elements);
   }

   @Override
   public ObservedKind kind() {
      return ObservedKind.ARRAY;
   }

   @Override
   public void nestInto(NestedTallies nested, InferenceBudget budget) {
      nested.addElements(elements, budget);
   }
}
