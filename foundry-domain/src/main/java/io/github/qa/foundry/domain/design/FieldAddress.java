package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/** Where a value field sits: its operation, and its path in the example. */
public record FieldAddress(OperationKey operation, ValuePath path) {
   /** The address of a property of this object field. */
   FieldAddress property(String property) {
      return new FieldAddress(operation, path.property(property));
   }

   /** The address of an element of this array field. */
   FieldAddress element(int index) {
      return new FieldAddress(operation, path.element(index));
   }
}
