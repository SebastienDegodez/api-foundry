package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Identifies an example: its operation and the technique that produced it, one
 * example per operation and technique (E1.2).
 */
public record ExampleKey(OperationKey operation, Technique technique) {
   /** The example's name within its operation: the technique's name. */
   public String name() {
      return technique.text();
   }
}
