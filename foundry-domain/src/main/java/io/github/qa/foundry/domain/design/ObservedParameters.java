package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The path and query values of an observed call by name, each a JSON string, as
 * its candidate keeps them.
 */
final class ObservedParameters {
   private final SequencedMap<String, ExampleValue> values;

   ObservedParameters(SequencedMap<String, ExampleValue> values) {
      this.values = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(values));
   }

   Optional<ExampleValue> named(String name) {
      return Optional.ofNullable(values.get(name));
   }
}
