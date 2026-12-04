package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** What a response carries: its media type and its optional body. */
public record Payload(MediaType mediaType, Optional<ExampleValue> body) {
   /**
    * The same payload with the body field at {@code path} set to {@code value}.
    */
   Payload withBodyField(FieldPath path, ExampleValue value) {
      return new Payload(mediaType, body.map(json -> json.replaced(path, Optional.of(value))));
   }
}
