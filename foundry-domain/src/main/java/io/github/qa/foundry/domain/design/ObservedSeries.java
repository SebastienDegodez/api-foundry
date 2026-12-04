package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The values one field took across the calls of a class, as far as Foundry
 * keeps them (E2.14): the first, and whether every later one equalled it.
 */
record ObservedSeries(ExampleValue first, ValueStability stability) {
   static ObservedSeries of(ExampleValue first) {
      return new ObservedSeries(first, ValueStability.STABLE);
   }

   ObservedSeries next(ExampleValue value) {
      return new ObservedSeries(first, stability.after(first, value));
   }

   /**
    * The Microcks expression of a field that changed at every call within one
    * form; none for any other.
    */
   Optional<ExampleValue> expression(SchemaSpec schema) {
      return Optional.of(stability).filter(ValueStability.UNSTABLE::equals)
            .flatMap(unstable -> DynamicForm.of(first).expressionOf(first, schema));
   }

   /** Whether its first value is one the sender masked (E2.15). */
   boolean isMasked() {
      return MaskedText.masks(first);
   }

   /**
    * Whether its first value is a text that holds {@code {{}, a Microcks template
    * opening (E2.14).
    */
   boolean holdsTemplate() {
      return first.isText() && first.text().contains("{{");
   }
}
