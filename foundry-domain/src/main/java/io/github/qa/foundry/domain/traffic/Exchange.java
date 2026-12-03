package io.github.qa.foundry.domain.traffic;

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
}
