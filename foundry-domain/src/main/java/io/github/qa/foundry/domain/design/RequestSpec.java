package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   /** The member of an OpenAI-compatible request that asks for a stream. */
   static final String STREAM = "stream";

   ExampleRequest nominalRequest() {
      return new ExampleRequest(parameters.nominalValues(), nominalBody());
   }

   /**
    * The nominal request whose path parameters take a value absent from the
    * contract, for an error example of the response {@code status}.
    */
   ExampleRequest absentRequest(Set<String> pathParameters, String status) {
      return new ExampleRequest(parameters.absentValues(pathParameters, status), nominalBody());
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
      return new ExampleRequest(parameters.nominalValues(), violation.applyTo(nominalBody()));
   }

   /** The nominal request, that one field set to the value. */
   ExampleRequest requestWith(RequestField field, ExampleValue value) {
      if (field.isInBody()) {
         return new ExampleRequest(parameters.nominalValues(),
               body.map(schema -> schema.valueWith(field.path(), value)));
      }
      return new ExampleRequest(parameters.nominalValuesWith(field.path(), value), nominalBody());
   }

   /** Its scalar parameters, then the scalar fields of its body. */
   List<RequestField> fields() {
      return Stream.concat(parameters.fields().stream(),
            body.stream().flatMap(schema -> schema.bodyFields(FieldPath.root()).stream())).toList();
   }

   private Optional<ExampleValue> nominalBody() {
      return body.flatMap(SchemaSpec::nominalValue);
   }
}
