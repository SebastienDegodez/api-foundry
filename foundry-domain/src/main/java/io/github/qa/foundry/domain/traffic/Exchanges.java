package io.github.qa.foundry.domain.traffic;

import java.util.List;
import java.util.stream.Stream;

/** Exchanges, in the order they were received. */
public final class Exchanges {
   private final List<Exchange> exchanges;

   public Exchanges(List<Exchange> exchanges) {
      this.exchanges = List.copyOf(exchanges);
   }

   public Stream<Exchange> stream() {
      return exchanges.stream();
   }

   public int count() {
      return exchanges.size();
   }

   /** How many lack their response body (E2.3). */
   public long incompleteCount() {
      return exchanges.stream().filter(exchange -> !exchange.complete()).count();
   }
}
