package io.github.qa.foundry.domain.traffic;

import java.util.Collections;
import java.util.Map;
import java.util.SequencedMap;
import java.util.TreeMap;
import java.util.stream.Collectors;
import java.util.stream.Stream;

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

   /**
    * The names of its credential headers whose value is not masked (§11 Données,
    * E2.17).
    */
   Stream<String> exposedCredentials() {
      return headers.entrySet().stream().filter(header -> CredentialHeader.exposes(header.getKey(), header.getValue()))
            .map(Map.Entry::getKey);
   }

   /** The same headers but those carrying a credential (§11 Données). */
   Headers withoutCredentials() {
      return new Headers(headers.entrySet().stream().filter(header -> !CredentialHeader.carries(header.getKey()))
            .collect(Collectors.toMap(Map.Entry::getKey, Map.Entry::getValue, (first, second) -> first, TreeMap::new)));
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
