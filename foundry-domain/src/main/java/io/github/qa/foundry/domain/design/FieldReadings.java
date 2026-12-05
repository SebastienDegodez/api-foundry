package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Set;
import java.util.stream.Stream;

/**
 * What one call gave each field its contract declares for its operation and
 * status, in contract order (E2.16).
 */
final class FieldReadings {
   private final List<FieldReading> readings;
   private final Set<ValuePath> required;

   /** What the call gave each field, and where a body always carries one. */
   FieldReadings(List<FieldReading> readings, Set<ValuePath> required) {
      this.readings = List.copyOf(readings);
      this.required = Set.copyOf(required);
   }

   /** One partition per field, the class of the call. */
   FieldPartitions partitions() {
      return new FieldPartitions(readings.stream().map(FieldReading::partition).toList());
   }

   /** A note {@code OutsideContract} per field whose value is outside. */
   List<ValueNote> outside() {
      return readings.stream().filter(reading -> reading.isOutside() || missing(reading))
            .map(reading -> reading.field().outsideNote()).toList();
   }

   /** A required property the call's body lacks: outside the contract. */
   private boolean missing(FieldReading reading) {
      return reading.value().isEmpty() && required.contains(reading.field().path());
   }

   /** The fields the call carries, in contract order. */
   Stream<FieldReading> present() {
      return readings.stream().filter(reading -> reading.value().isPresent());
   }
}
