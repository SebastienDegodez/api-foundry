package io.github.qa.foundry.domain.traffic;

import java.util.Optional;
import java.util.stream.Stream;

/**
 * One HTTP call the observed service answered, normalised from an HTTP server
 * span (E2.7): where it comes from, the flow it belongs to (E2.4) and the trace
 * of its span (E2.9), its request and its response, with their headers and
 * bodies as the sender recorded them (E2.2).
 */
public record Exchange(ExchangeOrigin origin, HttpCall call) {
   /** An exchange of no named flow. */
   public Exchange(ExchangeRequest request, ExchangeResponse response) {
      this(Flow.unnamed(), new HttpCall(request, response));
   }

   /** An exchange of that flow, of no known trace. */
   public Exchange(Flow flow, HttpCall call) {
      this(ExchangeOrigin.of(flow), call);
   }

   /** The flow it belongs to (E2.4). */
   public Flow flow() {
      return origin.flow();
   }

   /** The trace of the span it was read from, none for a HAR call (E2.9). */
   public Optional<TraceId> trace() {
      return origin.trace();
   }

   public ExchangeRequest request() {
      return call.request();
   }

   public ExchangeResponse response() {
      return call.response();
   }

   /**
    * Whether the exchange carries its response body: without it, the candidate
    * example it gives is marked incomplete (E2.3).
    */
   public boolean complete() {
      return response().message().body().isPresent();
   }

   /**
    * The names of the credential headers its request or response carries unmasked
    * (§11 Données, E2.17).
    */
   Stream<String> exposedCredentials() {
      return Stream.concat(request().message().exposedCredentials(), response().message().exposedCredentials());
   }

   /**
    * The names of the credential parameters its request's query carries unmasked
    * (§11 Données, E2.17).
    */
   Stream<String> exposedQueryCredentials(CredentialQuery credentials) {
      return request().line().target().exposedCredentials(credentials);
   }

   /**
    * The same exchange without its credential headers and query parameters (§11
    * Données, E2.17).
    */
   Exchange withoutCredentials(CredentialQuery credentials) {
      ExchangeRequest request = request();
      return new Exchange(origin,
            new HttpCall(
                  new ExchangeRequest(
                        new RequestLine(request.line().method(),
                              request.line().target().withoutCredentials(credentials)),
                        request.message().withoutCredentials()),
                  new ExchangeResponse(response().status(), response().message().withoutCredentials())));
   }
}
