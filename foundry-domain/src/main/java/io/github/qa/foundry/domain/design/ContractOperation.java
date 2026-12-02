package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * One operation of a REST contract: its key and what it exchanges, its request
 * and every response it declares.
 */
public record ContractOperation(OperationKey operation, OperationSpec spec) {
   /**
    * The {@code nominal} example of the operation: its request's nominal values
    * and its first declared success response; none without a success response.
    */
   public Optional<Example> nominalExample() {
      ExampleLabel label = ExampleLabel.of(Technique.NOMINAL);
      ExampleKey key = new ExampleKey(operation, ExampleName.of(label));
      return spec.nominalExchange().map(exchange -> new Example(key, label, exchange));
   }

   /**
    * The example of a designed value of one field, labelled and named after it;
    * none when the operation declares no response for it.
    */
   Optional<Example> exampleWith(ExampleLabel label, RequestField field, DesignedValue value) {
      ExampleKey key = new ExampleKey(operation, ExampleName.of(label, field.path(), value.caseName()));
      return spec.exchangeWith(field, value).map(exchange -> new Example(key, label, exchange));
   }

   CoverageGap gap(ExampleLabel label, RequestField field, GapReason reason) {
      return new CoverageGap(operation, field.path().text(), label, reason);
   }

   boolean declaresValidationError() {
      return spec.declaresValidationError();
   }

   List<RequestField> fields() {
      return spec.fields();
   }
}
