package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;

/** The parameters of an operation by name, in contract order. */
public final class ParameterSpecs {
   private final SequencedMap<String, SchemaSpec> parameters;

   public ParameterSpecs(SequencedMap<String, SchemaSpec> parameters) {
      this.parameters = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(parameters));
   }

   public static ParameterSpecs none() {
      return new ParameterSpecs(new LinkedHashMap<>());
   }

   Optional<SchemaSpec> schema(String name) {
      return Optional.ofNullable(parameters.get(name));
   }

   /** The parameters whose schema resolves to a value, with that value. */
   ExampleParameters nominalValues(ExampleValues values) {
      SequencedMap<String, ExampleValue> resolved = new LinkedHashMap<>();
      parameters
            .forEach((name, schema) -> values.parameter(name, schema).ifPresent(value -> resolved.put(name, value)));
      return new ExampleParameters(resolved);
   }
}
