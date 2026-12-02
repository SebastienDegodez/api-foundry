package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Optional<ExampleExchange> nominalExchange(ExampleValues values) {
      return responses.nominal()
            .map(response -> new ExampleExchange(request.nominalRequest(values), response.nominal(values)));
   }
}
