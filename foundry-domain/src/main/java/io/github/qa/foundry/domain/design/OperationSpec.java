package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Optional<ExampleExchange> nominalExchange() {
      return responses.nominal().map(response -> new ExampleExchange(request.nominalRequest(), response.nominal()));
   }

   /**
    * One example per declared error response: the validation error response gets
    * one negative per constraint of the body when it has any, every other error
    * response one {@code declared-error} example whose path parameters take a
    * value absent from the contract (E1.2, E1.17).
    */
   Stream<Example> errorExamples(OperationKey operation, Set<String> pathParameters) {
      List<ConstraintViolation> violations = request.violations();
      Optional<ResponseSpec> validation = responses.validation().filter(response -> !violations.isEmpty());
      return responses.errors()
            .flatMap(response -> validation.filter(response::equals).isPresent()
                  ? violations.stream().map(violation -> negative(operation, violation, response))
                  : Stream.of(declaredError(operation, pathParameters, response)));
   }

   /**
    * Whether its request offers a stream that none of its responses describes
    * (E1.4).
    */
   boolean streamNotDescribed() {
      return request.offersStream() && !responses.describeStream();
   }

   /** Whether it declares an error response. */
   boolean declaresError() {
      return responses.errors().findAny().isPresent();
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
      return responses.validation().isPresent();
   }

   List<RequestField> fields() {
      return request.fields();
   }

   private Optional<ResponseSpec> response(DesignedValue value) {
      return value.valid() ? responses.nominal() : responses.validation();
   }

   private Example negative(OperationKey operation, ConstraintViolation violation, ResponseSpec response) {
      return new Example(new ExampleKey(operation, violation.exampleName()),
            ExampleLabel.of(Technique.CONSTRAINT_NEGATIVE),
            new ExampleExchange(request.violating(violation), response.nominal()));
   }

   private Example declaredError(OperationKey operation, Set<String> pathParameters, ResponseSpec response) {
      ExampleLabel label = ExampleLabel.of(Technique.DECLARED_ERROR);
      return new Example(new ExampleKey(operation, ExampleName.of(label, response.status())), label,
            new ExampleExchange(request.absentRequest(pathParameters, response.status()), response.nominal()));
   }
}
