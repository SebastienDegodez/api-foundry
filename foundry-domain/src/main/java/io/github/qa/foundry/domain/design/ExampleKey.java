package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Identifies an example: its operation, the technique that produced it and its
 * name within the operation (E1.2). A nominal example is named after its
 * technique; a scenario example after its scenario and row (E1.3).
 */
public record ExampleKey(OperationKey operation, Technique technique, String name) {
   /** The key of the one example a technique designs for an operation. */
   public ExampleKey(OperationKey operation, Technique technique) {
      this(operation, technique, technique.text());
   }
}
