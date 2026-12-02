package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * One example of an operation: its key, the technique and algorithm that
 * produced it (E1.2, E1.12), and the request and response it exchanges.
 */
public record Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange) {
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
