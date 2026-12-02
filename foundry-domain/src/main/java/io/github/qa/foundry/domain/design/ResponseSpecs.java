package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;

/** Every response an operation declares, in contract order. */
public final class ResponseSpecs {
   private final List<ResponseSpec> responses;

   public ResponseSpecs(List<ResponseSpec> responses) {
      this.responses = List.copyOf(responses);
   }

   Stream<String> fieldNames() {
      return responses.stream().flatMap(response -> response.content().stream())
            .flatMap(content -> content.body().schema().stream()).flatMap(SchemaSpec::fieldNames);
   }

   /**
    * The first declared success response (2xx), the one a nominal example takes.
    */
   Optional<ResponseSpec> nominal() {
      return responses.stream().filter(ResponseSpec::isSuccess).findFirst();
   }
}
