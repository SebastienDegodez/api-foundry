package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The response of an observed call: its status as text, as APIExamples v1alpha1
 * writes it, and its body, if the sender recorded one.
 */
public record ObservedResponse(String status, Optional<ObservedBody> body) {
   ExampleResponse example() {
      return new ExampleResponse(status,
            body.map(observed -> new Payload(observed.mediaType(), Optional.of(observed.value()))));
   }
}
