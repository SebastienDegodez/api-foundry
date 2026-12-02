package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;
import java.util.function.BiConsumer;

/** The parameters of an example request by name, in contract order. */
public final class ExampleParameters {
   private final SequencedMap<String, ExampleValue> parameters;

   public ExampleParameters(SequencedMap<String, ExampleValue> parameters) {
      this.parameters = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(parameters));
   }

   public boolean isEmpty() {
      return parameters.isEmpty();
   }

   public void forEach(BiConsumer<String, ExampleValue> parameter) {
      parameters.forEach(parameter);
   }
}
