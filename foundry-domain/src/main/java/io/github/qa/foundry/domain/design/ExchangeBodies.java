package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.stream.Stream;

/**
 * The request and response bodies of one observed exchange, as the sender
 * recorded them (E4.7).
 */
public record ExchangeBodies(Optional<String> request, Optional<String> response) {
   /** The values it carries, each once, however many times it carries it. */
   Stream<TrafficValue> values() {
      return Stream.concat(request.stream(), response.stream()).flatMap(body -> BodyScalars.of(body).stream())
            .distinct();
   }
}
