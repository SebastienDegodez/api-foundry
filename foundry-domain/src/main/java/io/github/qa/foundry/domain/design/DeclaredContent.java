package io.github.qa.foundry.domain.design;

/** The content a response declares: its media type and its body. */
public record DeclaredContent(MediaType mediaType, BodySpec body) {
   Payload nominalPayload(ExampleValues values) {
      return new Payload(mediaType, body.nominalValue(values));
   }
}
