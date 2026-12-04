package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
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

   /**
    * The same example exchanging {@code rewritten}, the value at the trace's path
    * traced in place of what was traced and noted there (E2.14, E2.15).
    */
   Example rewritten(ExampleExchange rewritten, ValueTrace trace) {
      return new Example(heading, new TracedExchange(rewritten, values().traced(trace)));
   }

   /**
    * The same example with the value it holds at that path traced to that origin,
    * unless it traces a value there already (E2.3).
    */
   Example tracedAs(ValuePath path, ExampleValue value, ValueOrigin origin) {
      if (values().traces(path)) {
         return this;
      }
      return new Example(heading, new TracedExchange(exchange(), values().plus(new ValueTrace(path, value, origin))));
   }

   /** The same example with that note on one of its values (E2.15). */
   Example noted(ValueNote note) {
      return new Example(heading, new TracedExchange(exchange(), values().noted(List.of(note))));
   }

   /**
    * Whether one of its values comes from the AI: the example then goes to the AI
    * examples file (E4.4).
    */
   public boolean isSuggestedByAi() {
      return values().holdsAiValue();
   }

   /** Whether the contract accepts every value of the example (E1.3). */
   public boolean isValid() {
      return traced.isValid();
   }
}
