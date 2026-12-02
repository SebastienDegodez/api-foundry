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
}
