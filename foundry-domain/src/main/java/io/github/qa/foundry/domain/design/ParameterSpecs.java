package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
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

   /** The parameters whose schema resolves to a value, with that value. */
   ExampleParameters nominalValues() {
      return valuesWith(FieldPath.root(), Optional.empty());
   }

   /** The nominal values, the parameter of that name set to the value. */
   ExampleParameters nominalValuesWith(FieldPath name, ExampleValue value) {
      return valuesWith(name, Optional.of(value));
   }

   /** The scalar parameters, as request fields. */
   List<RequestField> fields() {
      return parameters.entrySet().stream().filter(parameter -> parameter.getValue().isScalar())
            .map(parameter -> new RequestField(FieldLocation.PARAMETER, FieldPath.of(parameter.getKey()),
                  parameter.getValue()))
            .toList();
   }

   private ExampleParameters valuesWith(FieldPath name, Optional<ExampleValue> value) {
      SequencedMap<String, ExampleValue> values = new LinkedHashMap<>();
      parameters.forEach((parameter, schema) -> value.filter(given -> name.text().equals(parameter))
            .or(schema::nominalValue).ifPresent(resolved -> values.put(parameter, resolved)));
      return new ExampleParameters(values);
   }
}
