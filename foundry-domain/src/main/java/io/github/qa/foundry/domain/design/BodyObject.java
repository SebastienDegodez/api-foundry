package io.github.qa.foundry.domain.design;

/** An observed JSON object: its members, by name, in their order. */
record BodyObject(BodyMembers members) implements BodyValue {
   @Override
   public ObservedKind kind() {
      return ObservedKind.OBJECT;
   }

   @Override
   public void nestInto(NestedTallies nested, InferenceBudget budget) {
      nested.addMembers(members, budget);
   }
}
