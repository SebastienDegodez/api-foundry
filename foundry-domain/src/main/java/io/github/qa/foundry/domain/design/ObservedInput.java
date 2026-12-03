package io.github.qa.foundry.domain.design;

import java.net.URLDecoder;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * What an observed request sends besides its path: its query
 * ({@code size=S&flavour=vanilla}, empty when none) and its body, if any.
 */
public record ObservedInput(String query, Optional<ObservedBody> body) {
   private static final String PAIRS = "&";
   private static final String EQUALS = "=";

   /** Its query parameters by name, decoded, each written as a JSON string. */
   SequencedMap<String, ExampleValue> queryParameters() {
      SequencedMap<String, ExampleValue> parameters = new LinkedHashMap<>();
      Arrays.stream(query.split(PAIRS)).filter(pair -> !pair.isEmpty()).map(pair -> pair.split(EQUALS, 2))
            .forEach(pair -> parameters.putIfAbsent(decoded(pair[0]),
                  ExampleValue.ofText(decoded(Arrays.stream(pair).skip(1).findFirst().orElse("")))));
      return parameters;
   }

   private static String decoded(String text) {
      return URLDecoder.decode(text, StandardCharsets.UTF_8);
   }
}
