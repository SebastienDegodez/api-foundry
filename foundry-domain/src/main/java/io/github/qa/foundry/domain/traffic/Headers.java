package io.github.qa.foundry.domain.traffic;

import java.util.Collections;
import java.util.SequencedMap;
import java.util.TreeMap;

/**
 * The headers of a request or a response by lower-case name, in name order, as
 * the span recorded them ({@code http.request.header.content-type}) (E2.7).
 */
public final class Headers {
   private final SequencedMap<String, String> headers;

   public Headers(SequencedMap<String, String> headers) {
      this.headers = Collections.unmodifiableSequencedMap(new TreeMap<>(headers));
   }

   public SequencedMap<String, String> values() {
      return headers;
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof Headers same && headers.equals(same.headers);
   }

   @Override
   public int hashCode() {
      return headers.hashCode();
   }
}
