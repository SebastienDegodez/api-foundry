package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/** The values a schema enumerates, in contract order. */
public final class EnumeratedValues {
   private final List<ExampleValue> values;

   public EnumeratedValues(List<ExampleValue> values) {
      this.values = List.copyOf(values);
   }

   public static EnumeratedValues none() {
      return new EnumeratedValues(List.of());
   }

   Optional<ExampleValue> first() {
      return values.stream().findFirst();
   }
}
