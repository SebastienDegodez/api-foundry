package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * The values a concrete path gives the parameters of an operation's path
 * template: {@code name = Millefeuille} for {@code /pastry/Millefeuille} and
 * {@code /pastry/{name}}.
 */
public final class PathValues {
   private final SequencedMap<String, String> values;

   public PathValues(SequencedMap<String, String> values) {
      this.values = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(values));
   }

   int count() {
      return values.size();
   }

   /**
    * These values as example parameters, each a JSON string, followed by the other
    * parameters a path parameter does not already name.
    */
   SequencedMap<String, ExampleValue> withParameters(SequencedMap<String, ExampleValue> others) {
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      values.forEach((name, value) -> parameters.put(name, ExampleValue.ofText(value)));
      others.forEach(parameters::putIfAbsent);
      return parameters;
   }
}
