package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Set;

/**
 * What the error examples of one operation are designed with: its key, the
 * parameters its path template names, and the value resolution of the
 * generation (E1.8).
 */
record ErrorExampleContext(OperationKey operation, Set<String> pathParameters, ValueResolution resolution) {
   /** Fresh values for one example, traced on their own. */
   ExampleValues values() {
      return new ExampleValues(operation, resolution);
   }
}
