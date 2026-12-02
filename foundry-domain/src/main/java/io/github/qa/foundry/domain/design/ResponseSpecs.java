package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/** Every response an operation declares, in contract order. */
public final class ResponseSpecs {
   private static final List<String> VALIDATION_ERRORS = List.of("400", "422");

   private final List<ResponseSpec> responses;

   public ResponseSpecs(List<ResponseSpec> responses) {
      this.responses = List.copyOf(responses);
   }

   /**
    * The first declared success response (2xx), the one a nominal example takes.
    */
   Optional<ResponseSpec> nominal() {
      return responses.stream().filter(ResponseSpec::isSuccess).findFirst();
   }

   /**
    * The declared response an invalid value takes: {@code 400}, else {@code 422};
    * none is invented (E1.2).
    */
   Optional<ResponseSpec> validationError() {
      return VALIDATION_ERRORS.stream()
            .flatMap(status -> responses.stream().filter(response -> response.hasStatus(status))).findFirst();
   }
}
