package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.Optional;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Stream<String> fieldNames() {
      return Stream.concat(request.fieldNames(), responses.fieldNames());
   }

   Optional<ExampleExchange> nominalExchange(ExampleValues values) {
      return responses.nominal()
            .map(response -> new ExampleExchange(request.nominalRequest(values), response.nominal(values)));
   }
}
