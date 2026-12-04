package io.github.qa.foundry.domain.design;

/**
 * How a field's value went across the calls of one class (E2.14): equal to its
 * first value on every call, changed within one {@link DynamicForm} of the
 * table, or changed otherwise.
 */
enum ValueStability {
   STABLE, UNSTABLE, MIXED;

   /** The stability once a call of the class gave the field {@code value}. */
   ValueStability after(ExampleValue first, ExampleValue value) {
      if (this == MIXED || first.equals(value)) {
         return this;
      }
      if (DynamicForm.of(first).holds(value)) {
         return UNSTABLE;
      }
      return MIXED;
   }
}
