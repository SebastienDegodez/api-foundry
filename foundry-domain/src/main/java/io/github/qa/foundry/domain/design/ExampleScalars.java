package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * The scalar values of a named example, as text: those of its request
 * parameters by name ({@code orderId}), those of its success body by JSON
 * pointer ({@code /id}). Read to choose a coherent example, never written.
 */
public record ExampleScalars(SequencedMap<String, String> parameters, SequencedMap<String, String> body) {
   public ExampleScalars {
      parameters = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(parameters));
      body = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(body));
   }
}
