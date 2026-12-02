package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;
import java.util.stream.Stream;

import java.util.Optional;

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

   private Example negative(OperationKey operation, ConstraintViolation violation, ResponseSpec response) {
      return new Example(new ExampleKey(operation, violation.exampleName()), Technique.CONSTRAINT_NEGATIVE,
            new ExampleExchange(request.violating(violation), response.nominal()));
   }

   private Example declaredError(OperationKey operation, Set<String> pathParameters, ResponseSpec response) {
      return new Example(new ExampleKey(operation, "declared-error-" + response.status()), Technique.DECLARED_ERROR,
            new ExampleExchange(request.absentRequest(pathParameters, response.status()), response.nominal()));
   }
}
