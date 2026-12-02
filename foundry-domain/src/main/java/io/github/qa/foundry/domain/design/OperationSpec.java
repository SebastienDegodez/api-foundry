package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Optional<ExampleExchange> nominalExchange() {
      return responses.nominal().map(response -> new ExampleExchange(request.nominalRequest(), response.nominal()));
   }

   /**
    * The nominal request with the field set to the value, and the response the
    * value takes: the nominal response for a valid value, the validation error
    * response for an invalid one; none when the operation declares no such
    * response.
    */
   Optional<ExampleExchange> exchangeWith(RequestField field, DesignedValue value) {
      return response(value)
            .map(response -> new ExampleExchange(request.requestWith(field, value.value()), response.nominal()));
   }

   boolean declaresValidationError() {
      return responses.validationError().isPresent();
   }

   List<RequestField> fields() {
      return request.fields();
   }

   private Optional<ResponseSpec> response(DesignedValue value) {
      return value.valid() ? responses.nominal() : responses.validationError();
   }
}
