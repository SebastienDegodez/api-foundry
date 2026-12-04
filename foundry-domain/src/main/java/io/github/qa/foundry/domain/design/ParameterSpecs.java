package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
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

   /** The schema of the parameter of that name, if the operation declares it. */
   Optional<SchemaSpec> schema(String name) {
      return Optional.ofNullable(parameters.get(name));
   }

   /** The names of its parameters, in contract order. */
   List<String> names() {
      return List.copyOf(parameters.sequencedKeySet());
   }

   Stream<String> fieldNames() {
      return parameters.entrySet().stream()
            .flatMap(parameter -> Stream.concat(Stream.of(parameter.getKey()), parameter.getValue().fieldNames()));
   }

   /**
    * The nominal values, where each parameter named in {@code absent} takes a
    * value the contract does not declare for it, for an error example of the
    * response {@code status}.
    */
   ExampleParameters absentValues(Set<String> absent, String status, ExampleValues values) {
      SequencedMap<String, ExampleValue> resolved = new LinkedHashMap<>();
      parameters.forEach((name,
            schema) -> (absent.contains(name)
                  ? Optional.of(schema.absentValue(name, status))
                  : values.parameter(name, schema)).ifPresent(value -> resolved.put(name, value)));
      return new ExampleParameters(resolved);
   }

   /** The parameters whose schema resolves to a value, with that value. */
   ExampleParameters nominalValues(ExampleValues values) {
      return valuesWith(FieldPath.root(), Optional.empty(), values);
   }

   /**
    * The nominal values, the parameter of that name set to the designed value,
    * which is not resolved but traced to its technique.
    */
   ExampleParameters nominalValuesWith(FieldPath name, ResolvedValue designed, ExampleValues values) {
      return valuesWith(name, Optional.of(designed), values);
   }

   /** The scalar parameters, as request fields. */
   List<RequestField> fields() {
      return parameters.entrySet().stream().filter(parameter -> parameter.getValue().isScalar())
            .map(parameter -> new RequestField(FieldLocation.PARAMETER, FieldPath.of(parameter.getKey()),
                  parameter.getValue()))
            .toList();
   }

   private ExampleParameters valuesWith(FieldPath name, Optional<ResolvedValue> designed, ExampleValues values) {
      SequencedMap<String, ExampleValue> resolved = new LinkedHashMap<>();
      parameters.forEach((parameter, schema) -> designed.filter(given -> name.text().equals(parameter))
            .map(given -> values.designedParameter(parameter, schema, given))
            .or(() -> values.parameter(parameter, schema)).ifPresent(found -> resolved.put(parameter, found)));
      return new ExampleParameters(resolved);
   }

   /**
    * Whether the operation declares a parameter of that name, in its path, query
    * or headers (E2.18).
    */
   boolean declares(String name) {
      return parameters.containsKey(name);
   }
}
