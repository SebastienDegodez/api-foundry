package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.Optional;

/**
 * A body observed in traffic and its media type: JSON when its media type says
 * so, else written as one JSON string (E2.3).
 */
public record ObservedBody(String content, MediaType mediaType) {
   private static final String JSON = "json";

   /**
    * The value {@code schema.inference v1} reads in it: a JSON body as
    * {@link BodyReader} reads it, none when unreadable; any other body a string.
    */
   Optional<BodyValue> inferred() {
      return mediaType.value().toLowerCase(Locale.ROOT).contains(JSON)
            ? BodyReader.read(content)
            : Optional.of(new BodyScalar(ObservedKind.STRING));
   }

   ExampleValue value() {
      return mediaType.value().contains(JSON) ? new ExampleValue(content.strip()) : ExampleValue.ofText(content);
   }
}
