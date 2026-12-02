package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * One example of an operation: its key, the technique and algorithm that
 * produced it (E1.2, E1.12), the request and response it exchanges, and its
 * values with their origins (E1.8).
 */
public record Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange, ValueTraces values) {
   /** An example whose values are not traced. */
   public Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange) {
      this(key, label, exchange, ValueTraces.none());
   }

   public OperationKey operation() {
      return key.operation();
   }

   public Technique technique() {
      return label.technique();
   }

   public Optional<AlgorithmRef> algorithm() {
      return label.algorithm();
   }

   /** The example's name within its operation. */
   public String name() {
      return key.name().value();
   }

   public ExampleRequest request() {
      return exchange.request();
   }

   public ExampleResponse response() {
      return exchange.response();
   }
}
