package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * One example of an operation: its key, the technique and algorithm that
 * produced it (E1.2, E1.12), the request and response it exchanges, and its
 * values with their origins (E1.8); for an example a scenario produced, the
 * label also cites that scenario (E1.3).
 * <p>
 * Its heading names and labels it; its traced exchange holds the request, the
 * response and where their values came from.
 */
public record Example(ExampleHeading heading, TracedExchange traced) {
   /** An example whose values are not traced. */
   public Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange) {
      this(key, label, exchange, ValueTraces.none());
   }

   public Example(ExampleKey key, ExampleLabel label, ExampleExchange exchange, ValueTraces values) {
      this(new ExampleHeading(key, label), new TracedExchange(exchange, values));
   }

   public ExampleKey key() {
      return heading.key();
   }

   public ExampleLabel label() {
      return heading.label();
   }

   public ExampleExchange exchange() {
      return traced.exchange();
   }

   /** Its values with their origins and the notes on them (E1.8). */
   public ValueTraces values() {
      return traced.values();
   }

   public OperationKey operation() {
      return heading.operation();
   }

   public Technique technique() {
      return heading.technique();
   }

   public Optional<AlgorithmRef> algorithm() {
      return heading.algorithm();
   }

   /** The scenario the example comes from, if a scenario produced it (E1.3). */
   public Optional<ScenarioTrace> scenario() {
      return heading.scenario();
   }

   /** The example's name within its operation. */
   public String name() {
      return heading.name();
   }

   public ExampleRequest request() {
      return traced.request();
   }

   public ExampleResponse response() {
      return traced.response();
   }

   /** Whether the contract accepts every value of the example (E1.3). */
   public boolean isValid() {
      return traced.isValid();
   }
}
