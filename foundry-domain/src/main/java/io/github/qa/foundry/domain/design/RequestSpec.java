package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Optional;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   Stream<String> fieldNames() {
      return Stream.concat(parameters.fieldNames(), body.stream().flatMap(SchemaSpec::fieldNames));
   }

   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), body.flatMap(values::requestBody));
   }
}
