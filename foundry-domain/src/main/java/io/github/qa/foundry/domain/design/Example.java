package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * One example of an operation, produced by a technique (E1.2): its key and the
 * request and response it exchanges.
 */
public record Example(ExampleKey key, ExampleExchange exchange) {
   public OperationKey operation() {
      return key.operation();
   }

   public Technique technique() {
      return key.technique();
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
