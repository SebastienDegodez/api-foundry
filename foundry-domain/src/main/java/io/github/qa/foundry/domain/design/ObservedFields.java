package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/**
 * The scalar fields a contract declares for an operation and one response
 * status, in contract order: its parameters, its request body's properties,
 * then the properties of the response body of that status (E2.16).
 */
final class ObservedFields {
   private final List<ObservedField> fields;

   ObservedFields(List<ObservedField> fields) {
      this.fields = List.copyOf(fields);
   }

   static ObservedFields none() {
      return new ObservedFields(List.of());
   }

   /**
    * The class of a call of that operation and response shape: one partition per
    * field, and the value it gave each field, whose notes {@code OutsideContract}
    * its candidate carries.
    */
   CaseReading read(OperationKey operation, ResponseShape response, ObservedValues values) {
      FieldReadings readings = new FieldReadings(fields.stream().map(field -> field.readIn(values)).toList());
      return new CaseReading(new CaseKey(operation, new CaseSignature(response, readings.partitions())), readings);
   }
}
