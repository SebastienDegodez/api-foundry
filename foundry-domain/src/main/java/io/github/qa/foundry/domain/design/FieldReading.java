package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The value one call gave a field its contract declares, if it gave one
 * (E2.16).
 */
record FieldReading(ObservedField field, Optional<ExampleValue> value) {
   FieldPartition partition() {
      return field.partitionOf(value);
   }

   boolean isOutside() {
      return partition().isOutside();
   }
}
