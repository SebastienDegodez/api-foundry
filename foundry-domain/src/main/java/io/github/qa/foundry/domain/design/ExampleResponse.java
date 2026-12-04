package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The response of an example: status as text, as APIExamples v1alpha1 requires,
 * and its payload when the response declares a content.
 */
public record ExampleResponse(String status, Optional<Payload> payload) {
   /**
    * The same response with the body field at {@code path} set to {@code value}.
    */
   ExampleResponse withBodyField(FieldPath path, ExampleValue value) {
      return new ExampleResponse(status, payload.map(carried -> carried.withBodyField(path, value)));
   }
}
