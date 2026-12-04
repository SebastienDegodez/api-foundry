package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.stream.IntStream;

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
    * field, and a note {@code OutsideContract} per field outside the contract.
    */
   CaseReading read(OperationKey operation, ResponseShape response, ObservedValues values) {
      List<FieldPartition> partitions = fields.stream().map(field -> field.partitionIn(values)).toList();
      List<ValueNote> outside = IntStream.range(0, fields.size()).filter(index -> partitions.get(index).isOutside())
            .mapToObj(index -> fields.get(index).outsideNote()).toList();
      return new CaseReading(new CaseKey(operation, new CaseSignature(response, new FieldPartitions(partitions))),
            new ValueTraces(List.of(), outside));
   }
}
