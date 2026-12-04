package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The response of an observed call: its status as text, as APIExamples v1alpha1
 * writes it, and its body, if the sender recorded one.
 */
public record ObservedResponse(String status, Optional<ObservedBody> body) {
   /** Its status and the media type of its body, none without body (E2.16). */
   ResponseShape shape() {
      return new ResponseShape(status, body.map(ObservedBody::mediaType));
   }

   ExampleResponse example() {
      return new ExampleResponse(status,
            body.map(observed -> new Payload(observed.mediaType(), Optional.of(observed.value()))));
   }
}
