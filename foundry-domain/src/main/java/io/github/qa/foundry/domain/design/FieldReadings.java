package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * What one call gave each field its contract declares for its operation and
 * status, in contract order (E2.16).
 */
final class FieldReadings {
   private final List<FieldReading> readings;

   FieldReadings(List<FieldReading> readings) {
      this.readings = List.copyOf(readings);
   }

   /** One partition per field, the class of the call. */
   FieldPartitions partitions() {
      return new FieldPartitions(readings.stream().map(FieldReading::partition).toList());
   }

   /** A note {@code OutsideContract} per field whose value is outside. */
   List<ValueNote> outside() {
      return readings.stream().filter(FieldReading::isOutside).map(reading -> reading.field().outsideNote()).toList();
   }

   /** The fields the call carries, in contract order. */
   Stream<FieldReading> present() {
      return readings.stream().filter(reading -> reading.value().isPresent());
   }
}
