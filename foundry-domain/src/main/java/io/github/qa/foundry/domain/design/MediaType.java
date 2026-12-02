package io.github.qa.foundry.domain.design;

/** A media type, such as {@code application/json}. */
public record MediaType(String value) {
   /** The media type of an event stream, a streamed answer. */
   static final MediaType EVENT_STREAM = new MediaType("text/event-stream");
}
