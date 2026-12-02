package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One example of an operation, produced by a technique (E1.2): its key, its
 * technique, the request and response it exchanges, and its values with their
 * origins (E1.8).
 */
public record Example(ExampleKey key, Technique technique, ExampleExchange exchange, ValueTraces values) {
   /** An example whose values are not traced. */
   public Example(ExampleKey key, Technique technique, ExampleExchange exchange) {
      this(key, technique, exchange, ValueTraces.none());
   }

   public OperationKey operation() {
      return key.operation();
   }

   /** The example's name within its operation. */
   public String name() {
      return key.name();
   }

   public ExampleRequest request() {
      return exchange.request();
   }

   public ExampleResponse response() {
      return exchange.response();
   }
}
