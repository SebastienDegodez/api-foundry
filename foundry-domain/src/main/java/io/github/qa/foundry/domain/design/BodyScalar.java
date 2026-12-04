package io.github.qa.foundry.domain.design;

/**
 * An observed value whose content is not read: a string, a number, a boolean,
 * {@code null}, a masked string, or an object or array nested too deep.
 */
record BodyScalar(ObservedKind kind) implements BodyValue {
   @Override
   public void nestInto(NestedTallies nested, InferenceBudget budget) {
      // nothing nested is read
   }
}
