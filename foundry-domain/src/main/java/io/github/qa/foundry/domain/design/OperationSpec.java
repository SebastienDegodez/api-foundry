package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;
import java.util.Set;

/** What an operation exchanges: its request and its declared responses. */
public record OperationSpec(RequestSpec request, ResponseSpecs responses) {
   Stream<String> fieldNames() {
      return Stream.concat(request.fieldNames(), responses.fieldNames());
   }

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
   Stream<Example> errorExamples(ExampleContext context, Set<String> pathParameters) {
      List<ConstraintViolation> violations = request.violations();
      Optional<ResponseSpec> validation = responses.validation().filter(response -> !violations.isEmpty());
      return responses.errors()
            .flatMap(response -> validation.filter(response::equals).isPresent()
                  ? violations.stream().map(violation -> negative(context, violation, response))
                  : Stream.of(declaredError(context, pathParameters, response)));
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
    * The nominal request with the field set to the value, as {@code designed}
    * traces it, and the response the value takes: the nominal response for a valid
    * value, the validation error response for an invalid one; none when the
    * operation declares no such response.
    */
   Optional<ExampleExchange> exchangeWith(RequestField field, DesignedValue value, ResolvedValue designed,
         ExampleValues values) {
      return response(value).map(
            response -> new ExampleExchange(request.requestWith(field, designed, values), response.nominal(values)));
   }

   /**
    * The state field of its first success body: a top-level property it enumerates
    * whose name holds a state ({@link StateField#names}), the first in declaration
    * order (E3.5).
    */
   Optional<RequestField> stateField() {
      return responses.nominal().map(ResponseSpec::status).stream()
            .flatMap(status -> responses.bodyFields(status).stream())
            .filter(field -> field.path().names().size() == 1 && StateField.names(field.path().last()))
            .filter(field -> field.schema().enumeration().enumerates()).findFirst();
   }

   boolean declaresValidationError() {
      return responses.validation().isPresent();
   }

   List<RequestField> fields() {
      return request.fields();
   }

   /**
    * Its request's scalar fields, then those of the response body it declares for
    * {@code status} (E2.16).
    */
   ObservedFields observedFields(String status) {
      return new ObservedFields(observed(request.fields(), responses.bodyFields(status)),
            observed(request.requiredBodyFields(), responses.requiredBodyFields(status)));
   }

   private static List<ObservedField> observed(List<RequestField> request, List<RequestField> response) {
      return Stream.concat(request.stream().map(field -> new ObservedField(CallSide.REQUEST, field)),
            response.stream().map(field -> new ObservedField(CallSide.RESPONSE, field))).toList();
   }

   private Optional<ResponseSpec> response(DesignedValue value) {
      return value.valid() ? responses.nominal() : responses.validation();
   }

   private Example negative(ExampleContext context, ConstraintViolation violation, ResponseSpec response) {
      ExampleValues values = context.values();
      ExampleExchange exchange = new ExampleExchange(request.violating(violation, values), response.nominal(values));
      return new Example(new ExampleKey(context.operation(), violation.exampleName()),
            ExampleLabel.of(Technique.CONSTRAINT_NEGATIVE), exchange, violation.keptFrom(values.traces()));
   }

   private Example declaredError(ExampleContext context, Set<String> pathParameters, ResponseSpec response) {
      ExampleLabel label = ExampleLabel.of(Technique.DECLARED_ERROR);
      ExampleValues values = context.values();
      ExampleExchange exchange = new ExampleExchange(request.absentRequest(pathParameters, response.status(), values),
            response.nominal(values));
      return new Example(new ExampleKey(context.operation(), ExampleName.of(label, response.status())), label, exchange,
            values.traces());
   }
}
