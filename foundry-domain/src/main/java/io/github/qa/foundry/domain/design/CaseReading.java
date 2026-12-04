package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What a call tells of its class (E2.16): its key, and the value it gave each
 * field its contract declares, whose notes {@code OutsideContract} its
 * candidate carries and whose changes its class follows (E2.14).
 */
record CaseReading(CaseKey key, FieldReadings readings) {
   /** The notes of the fields whose value the contract does not allow. */
   ValueTraces outside() {
      return new ValueTraces(List.of(), readings.outside());
   }
}
