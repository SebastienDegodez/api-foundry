package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/**
 * A span as the OTLP reception reads it: its kind and its attributes. Only an
 * HTTP server span, a {@code SERVER} span that names its
 * {@code http.request.method}, its {@code url.path} and its
 * {@code http.response.status_code}, becomes an exchange, of the flow its
 * {@code service.name} and {@code server.address} name (E2.4); any other span
 * is ignored (E2.7).
 */
public record Span(SpanKind kind, SpanAttributes attributes) {
   /**
    * The exchange of an HTTP server span, its bodies read from the team's body
    * attributes (E2.2); none for any other span.
    */
   public Optional<Exchange> exchange(BodyAttributes bodies) {
      return Optional.of(kind).filter(SpanKind.SERVER::equals).flatMap(server -> attributes.requestLine())
            .flatMap(line -> attributes.status()
                  .map(status -> new Exchange(attributes.origin(),
                        new HttpCall(new ExchangeRequest(line, attributes.request(bodies.request())),
                              new ExchangeResponse(status, attributes.response(bodies.response()))))));
   }
}
