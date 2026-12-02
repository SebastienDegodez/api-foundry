package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * What the examples of one operation are designed with: its key and the value
 * resolution of the generation (E1.8).
 */
record ExampleContext(OperationKey operation, ValueResolution resolution) {
   /** Fresh values for one example, traced on their own. */
   ExampleValues values() {
      return new ExampleValues(operation, resolution);
   }
}
