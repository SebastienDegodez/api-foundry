package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * What an observed request sends besides its path: its query
 * ({@code size=S&flavour=vanilla}, empty when none) and its body, if any.
 */
public record ObservedInput(String query, Optional<ObservedBody> body) {
   /**
    * Its query parameters by name, decoded leniently ({@code +} a space, a bad
    * escape kept as written), each written as a JSON string.
    */
   SequencedMap<String, ExampleValue> queryParameters() {
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      QueryPairs.forEach(query,
            (name, value) -> parameters.putIfAbsent(decoded(name), ExampleValue.ofText(decoded(value))));
      return parameters;
   }

   private static String decoded(String text) {
      return PercentDecoding.query(text);
   }
}
