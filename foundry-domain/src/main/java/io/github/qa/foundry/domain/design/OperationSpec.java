package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Optional<ExampleExchange> nominalExchange() {
      return responses.nominal().map(response -> new ExampleExchange(request.nominalRequest(), response.nominal()));
   }
}
