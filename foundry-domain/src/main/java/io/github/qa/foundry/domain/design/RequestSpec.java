package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), body.flatMap(values::requestBody));
   }
}
