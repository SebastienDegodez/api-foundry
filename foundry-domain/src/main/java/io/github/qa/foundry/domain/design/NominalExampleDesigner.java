package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;

/**
 * Designs one {@code nominal} example per operation of a REST contract (E1.2).
 * Pure and deterministic: no clock, randomness or I/O. The response is the
 * operation's first declared success response; its body is the response's first
 * declared example, else the value its schema resolves to
 * ({@link NominalValueResolver}).
 */
public final class NominalExampleDesigner {

   public ExampleSet design(RestContract contract) {
      return new ExampleSet(contract.operations().stream().flatMap(operation -> design(operation).stream()).toList());
   }

   private static Optional<Example> design(ContractOperation operation) {
      return operation.nominalResponse().map(response -> new Example(operation.operation(), Technique.NOMINAL,
            request(operation), new ExampleResponse(response.status(), response.mediaType(), body(response))));
   }

   private static ExampleRequest request(ContractOperation operation) {
      Map<String, ExampleValue> parameters = new LinkedHashMap<>();
      operation.parameters().forEach(
            (name, schema) -> NominalValueResolver.resolve(schema).ifPresent(value -> parameters.put(name, value)));
      return new ExampleRequest(parameters, operation.requestBody().flatMap(NominalValueResolver::resolve));
   }

   private static Optional<ExampleValue> body(ResponseSpec response) {
      return response.firstDeclaredExample().map(ExampleValue::new)
            .or(() -> NominalValueResolver.resolve(response.schema()));
   }
}
