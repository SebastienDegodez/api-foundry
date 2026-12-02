package io.github.qa.foundry.domain.design;

/**
 * What an example exchanges, with its values' origins and the notes on them
 * (E1.8).
 */
public record TracedExchange(ExampleExchange exchange, ValueTraces values) {
   ExampleRequest request() {
      return exchange.request();
   }

   ExampleResponse response() {
      return exchange.response();
   }

   /** Whether the contract accepts every value of the exchange (E1.3). */
   boolean isValid() {
      return values.notes().stream().noneMatch(note -> ValueNote.OUTSIDE_CONTRACT.equals(note.reason()));
   }
}
