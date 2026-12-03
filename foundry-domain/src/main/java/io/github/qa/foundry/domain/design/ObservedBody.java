package io.github.qa.foundry.domain.design;

/**
 * A body observed in traffic and its media type: JSON when its media type says
 * so, else written as one JSON string (E2.3).
 */
public record ObservedBody(String content, MediaType mediaType) {
   private static final String JSON = "json";

   ExampleValue value() {
      return mediaType.value().contains(JSON) ? new ExampleValue(content.strip()) : ExampleValue.ofText(content);
   }
}
