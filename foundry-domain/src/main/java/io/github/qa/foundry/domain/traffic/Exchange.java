package io.github.qa.foundry.domain.traffic;

import java.util.stream.Stream;

/**
 * One HTTP call the observed service answered, normalised from an HTTP server
 * span (E2.7): its request and its response, with their headers and bodies as
 * the sender recorded them (E2.2).
 */
public record Exchange(ExchangeRequest request, ExchangeResponse response) {
   /**
    * Whether the exchange carries its response body: without it, the candidate
    * example it gives is marked incomplete (E2.3).
    */
   public boolean complete() {
      return response.message().body().isPresent();
   }

   /**
    * The names of the credential headers its request or response carries unmasked
    * (§11 Données, E2.17).
    */
   Stream<String> exposedCredentials() {
      return Stream.concat(request.message().exposedCredentials(), response.message().exposedCredentials());
   }

   /** The same exchange without its credential headers (§11 Données, E2.17). */
   Exchange withoutCredentials() {
      return new Exchange(new ExchangeRequest(request.line(), request.message().withoutCredentials()),
            new ExchangeResponse(response.status(), response.message().withoutCredentials()));
   }
}
