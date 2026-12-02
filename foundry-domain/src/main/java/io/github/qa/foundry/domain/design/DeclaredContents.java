package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * What a declared response carries: the content of its first declared media
 * type, if any, and every media type it declares, in contract order.
 */
public record DeclaredContents(Optional<DeclaredContent> content, List<MediaType> mediaTypes) {
   public DeclaredContents {
      mediaTypes = List.copyOf(mediaTypes);
   }

   /** Whether it describes an event stream ({@code text/event-stream}). */
   boolean describesStream() {
      return mediaTypes.contains(MediaType.EVENT_STREAM);
   }

   /** The nominal payload of its content, if any. */
   Optional<Payload> nominalPayload(ExampleValues values) {
      return content.map(declared -> declared.nominalPayload(values));
   }
}
