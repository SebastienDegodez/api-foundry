package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;

/** The parameters of an operation by name, in contract order. */
public final class ParameterSpecs {
   private final SequencedMap<String, SchemaSpec> parameters;

   public ParameterSpecs(SequencedMap<String, SchemaSpec> parameters) {
      this.parameters = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(parameters));
   }

   public static ParameterSpecs none() {
      return new ParameterSpecs(new LinkedHashMap<>());
   }

   /**
    * The nominal values, where each parameter named in {@code absent} takes a
    * value the contract does not declare for it, for an error example of the
    * response {@code status}.
    */
   ExampleParameters absentValues(Set<String> absent, String status) {
      SequencedMap<String, ExampleValue> values = new LinkedHashMap<>();
      parameters.forEach((name,
            schema) -> (absent.contains(name) ? Optional.of(schema.absentValue(name, status)) : schema.nominalValue())
                  .ifPresent(value -> values.put(name, value)));
      return new ExampleParameters(values);
   }

   /** The parameters whose schema resolves to a value, with that value. */
   ExampleParameters nominalValues() {
      SequencedMap<String, ExampleValue> values = new LinkedHashMap<>();
      parameters.forEach((name, schema) -> schema.nominalValue().ifPresent(value -> values.put(name, value)));
      return new ExampleParameters(values);
   }
}
