package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), body.flatMap(values::requestBody));
   }

   /**
    * The nominal request whose path parameters take a value absent from the
    * contract, for an error example of the response {@code status}.
    */
   ExampleRequest absentRequest(Set<String> pathParameters, String status, ExampleValues values) {
      return new ExampleRequest(parameters.absentValues(pathParameters, status, values),
            body.flatMap(values::requestBody));
   }

   /** One violation per constraint of the body, in contract order (E1.17). */
   List<ConstraintViolation> violations() {
      return body.stream().flatMap(schema -> schema.violations(FieldPath.root())).toList();
   }

   /** The nominal request with one field of its body violating its constraint. */
   ExampleRequest violating(ConstraintViolation violation, ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), violation.applyTo(body.flatMap(values::requestBody)));
   }
}
