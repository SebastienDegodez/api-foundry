package io.github.qa.foundry.domain.design;

/**
 * One value of an observed JSON body, as {@link BodyReader} read it: an object,
 * an array or a scalar of some {@link ObservedKind}.
 */
sealed interface BodyValue permits BodyObject, BodyArray, BodyScalar {
   ObservedKind kind();

   /** Adds what it holds, its members or its elements, to these tallies. */
   void nestInto(NestedTallies nested, InferenceBudget budget);
}
