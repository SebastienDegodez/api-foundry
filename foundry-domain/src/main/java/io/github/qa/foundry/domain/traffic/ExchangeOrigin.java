package io.github.qa.foundry.domain.traffic;

import java.util.Optional;

/**
 * Where an exchange comes from (E2.4, E2.9): the flow it belongs to and the
 * trace of the span it was read from, none for a HAR call.
 */
public record ExchangeOrigin(Flow flow, Optional<TraceId> trace) {
   /** An exchange of that flow, of no known trace. */
   public static ExchangeOrigin of(Flow flow) {
      return new ExchangeOrigin(flow, Optional.empty());
   }
}
