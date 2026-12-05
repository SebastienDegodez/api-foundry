package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The scalar fields a contract declares for an operation and one response
 * status, in contract order: its parameters, its request body's properties,
 * then the properties of the response body of that status (E2.16).
 */
final class ObservedFields {
   private final List<ObservedField> fields;
   private final List<ObservedField> required;

   /**
    * These fields, and those of them a body always carries, its required
    * properties.
    */
   ObservedFields(List<ObservedField> fields, List<ObservedField> required) {
      this.fields = List.copyOf(fields);
      this.required = List.copyOf(required);
   }

   static ObservedFields none() {
      return new ObservedFields(List.of(), List.of());
   }

   /**
    * The class of a call of that operation and response shape: one partition per
    * field, and the value it gave each field, whose notes {@code OutsideContract}
    * its candidate carries, a required property the body lacks included: a body of
    * another root type than the object declared lacks them all.
    */
   CaseReading read(OperationKey operation, ResponseShape response, ObservedValues values) {
      FieldReadings readings = new FieldReadings(fields.stream().map(field -> field.readIn(values)).toList(),
            required(values));
      return new CaseReading(new CaseKey(operation, new CaseSignature(response, readings.partitions())), readings);
   }

   /**
    * Where the bodies the call carries must hold a value: a body it does not carry
    * is incomplete, never missing a field.
    */
   private Set<ValuePath> required(ObservedValues values) {
      return required.stream().filter(field -> values.body(field.side()).carried()).map(ObservedField::path)
            .collect(Collectors.toUnmodifiableSet());
   }
}
