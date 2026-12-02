package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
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

   /** The parameters whose schema resolves to a value, with that value. */
   ExampleParameters nominalValues() {
      SequencedMap<String, ExampleValue> values = new LinkedHashMap<>();
      parameters.forEach((name, schema) -> schema.nominalValue().ifPresent(value -> values.put(name, value)));
      return new ExampleParameters(values);
   }
}
