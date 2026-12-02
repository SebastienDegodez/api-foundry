package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The values a schema declares: its example and its enumeration. */
public record DeclaredValues(Optional<ExampleValue> example, EnumeratedValues enumeration) {
   public static DeclaredValues none() {
      return new DeclaredValues(Optional.empty(), EnumeratedValues.none());
   }

   Optional<ExampleValue> first() {
      return example.or(enumeration::first);
   }

   /** Whether the contract declares this value, as example or enumerated. */
   boolean contains(ExampleValue value) {
      return example.filter(value::equals).isPresent() || enumeration.contains(value);
   }
}
