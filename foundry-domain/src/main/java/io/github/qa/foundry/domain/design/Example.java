package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * One example of an operation, produced by a technique (E1.2): its key, the
 * request and response it exchanges, its values with their origins (E1.8) and,
 * for an example a scenario produced, that scenario (E1.3).
 */
public record Example(ExampleKey key, ExampleExchange exchange, ValueTraces values, Optional<ScenarioTrace> scenario) {
   /** An example whose values are not traced. */
   public Example(ExampleKey key, ExampleExchange exchange) {
      this(key, exchange, ValueTraces.none());
   }

   /** An example no scenario produced. */
   public Example(ExampleKey key, ExampleExchange exchange, ValueTraces values) {
      this(key, exchange, values, Optional.empty());
   }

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

   /** Whether the contract accepts every value of the example. */
   public boolean isValid() {
      return values.notes().stream().noneMatch(note -> ValueNote.OUTSIDE_CONTRACT.equals(note.reason()));
   }
}
