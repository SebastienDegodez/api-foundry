package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Optional<ExampleExchange> nominalExchange(ExampleValues values) {
      return responses.nominal()
            .map(response -> new ExampleExchange(request.nominalRequest(values), response.nominal(values)));
   }

   /**
    * One example per declared error response: the validation error response gets
    * one negative per constraint of the body when it has any, every other error
    * response one {@code declared-error} example whose path parameters take a
    * value absent from the contract (E1.2, E1.17).
    */
   Stream<Example> errorExamples(ErrorExampleContext context, Set<String> pathParameters) {
      List<ConstraintViolation> violations = request.violations();
      Optional<ResponseSpec> validation = responses.validation().filter(response -> !violations.isEmpty());
      return responses.errors()
            .flatMap(response -> validation.filter(response::equals).isPresent()
                  ? violations.stream().map(violation -> negative(context, violation, response))
                  : Stream.of(declaredError(context, pathParameters, response)));
   }

   /** Whether it declares an error response. */
   boolean declaresError() {
      return responses.errors().findAny().isPresent();
   }

   private Example negative(ErrorExampleContext context, ConstraintViolation violation, ResponseSpec response) {
      ExampleValues values = context.values();
      ExampleExchange exchange = new ExampleExchange(request.violating(violation, values), response.nominal(values));
      return new Example(new ExampleKey(context.operation(), violation.exampleName()), Technique.CONSTRAINT_NEGATIVE,
            exchange, violation.keptFrom(values.traces()));
   }

   private Example declaredError(ErrorExampleContext context, Set<String> pathParameters, ResponseSpec response) {
      ExampleValues values = context.values();
      ExampleExchange exchange = new ExampleExchange(request.absentRequest(pathParameters, response.status(), values),
            response.nominal(values));
      return new Example(new ExampleKey(context.operation(), "declared-error-" + response.status()),
            Technique.DECLARED_ERROR, exchange, values.traces());
   }
}
