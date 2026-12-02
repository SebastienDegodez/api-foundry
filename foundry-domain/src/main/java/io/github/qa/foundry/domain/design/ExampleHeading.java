package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * What names and labels an example: its key within its operation, and the
 * technique, algorithm and scenario that produced it (E1.2, E1.3, E1.12).
 */
public record ExampleHeading(ExampleKey key, ExampleLabel label) {
   OperationKey operation() {
      return key.operation();
   }

   /** The example's name within its operation. */
   String name() {
      return key.name().value();
   }

   Technique technique() {
      return label.technique();
   }

   Optional<AlgorithmRef> algorithm() {
      return label.algorithm();
   }

   Optional<ScenarioTrace> scenario() {
      return label.scenario();
   }
}
