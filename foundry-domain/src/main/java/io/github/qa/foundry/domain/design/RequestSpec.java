package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   /** The member of an OpenAI-compatible request that asks for a stream. */
   static final String STREAM = "stream";

   ExampleRequest nominalRequest() {
      return new ExampleRequest(parameters.nominalValues(), body.flatMap(SchemaSpec::nominalValue));
   }

   /**
    * The nominal request whose path parameters take a value absent from the
    * contract, for an error example of the response {@code status}.
    */
   ExampleRequest absentRequest(Set<String> pathParameters, String status) {
      return new ExampleRequest(parameters.absentValues(pathParameters, status),
            body.flatMap(SchemaSpec::nominalValue));
   }

   /**
    * Whether its body offers a stream: a boolean property {@code stream}, the
    * OpenAI-compatible convention (E1.4).
    */
   boolean offersStream() {
      return body.filter(schema -> schema.declaresBoolean(STREAM)).isPresent();
   }

   /** One violation per constraint of the body, in contract order (E1.17). */
   List<ConstraintViolation> violations() {
      return body.stream().flatMap(schema -> schema.violations(FieldPath.root())).toList();
   }

   /** The nominal request with one field of its body violating its constraint. */
   ExampleRequest violating(ConstraintViolation violation) {
      return new ExampleRequest(parameters.nominalValues(), violation.applyTo(body.flatMap(SchemaSpec::nominalValue)));
   }
}
