package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * A declared response: status as text, as APIExamples v1alpha1 requires, the
 * content of its first declared media type, and every media type it declares,
 * in contract order.
 */
public record ResponseSpec(String status, Optional<DeclaredContent> content, List<MediaType> mediaTypes) {
   public ResponseSpec {
      mediaTypes = List.copyOf(mediaTypes);
   }

   /** A response that declares its content's media type only, if any. */
   public ResponseSpec(String status, Optional<DeclaredContent> content) {
      this(status, content, content.map(DeclaredContent::mediaType).stream().toList());
   }

   boolean isSuccess() {
      return status.startsWith("2");
   }

   /**
    * Whether it is an error response an example can reproduce: a three-digit
    * status in 4xx or 5xx; {@code default} and ranges such as {@code 4XX} are not.
    */
   boolean isError() {
      return status.matches("[45][0-9][0-9]");
   }

   boolean hasStatus(String other) {
      return status.equals(other);
   }

   /** Whether it describes an event stream ({@code text/event-stream}). */
   boolean describesStream() {
      return mediaTypes.contains(MediaType.EVENT_STREAM);
   }

   /**
    * The response of an example taking this response: same status, nominal
    * payload.
    */
   ExampleResponse nominal(ExampleValues values) {
      return new ExampleResponse(status, content.map(declared -> declared.nominalPayload(values)));
   }
}
