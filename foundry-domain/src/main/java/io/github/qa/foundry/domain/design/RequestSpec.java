package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;

/** The request of an operation: its parameters and its optional body schema. */
public record RequestSpec(ParameterSpecs parameters, Optional<SchemaSpec> body) {
   Stream<String> fieldNames() {
      return Stream.concat(parameters.fieldNames(), body.stream().flatMap(SchemaSpec::fieldNames));
   }

   /** The member of an OpenAI-compatible request that asks for a stream. */
   static final String STREAM = "stream";

   ExampleRequest nominalRequest(ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), nominalBody(values));
   }

   /**
    * The nominal request whose path parameters take a value absent from the
    * contract, for an error example of the response {@code status}.
    */
   ExampleRequest absentRequest(Set<String> pathParameters, String status, ExampleValues values) {
      return new ExampleRequest(parameters.absentValues(pathParameters, status, values), nominalBody(values));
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
   ExampleRequest violating(ConstraintViolation violation, ExampleValues values) {
      return new ExampleRequest(parameters.nominalValues(values), violation.applyTo(nominalBody(values)));
   }

   /**
    * The nominal request, that one field set to the designed value and traced to
    * its technique; a body field the nominal body leaves out (required-only mode)
    * is added.
    */
   ExampleRequest requestWith(RequestField field, ResolvedValue designed, ExampleValues values) {
      if (field.isInBody()) {
         ExampleParameters nominalParameters = parameters.nominalValues(values);
         ExampleValue body = nominalBody(values).orElse(ExampleValue.EMPTY_OBJECT);
         return new ExampleRequest(nominalParameters,
               Optional.of(body.replaced(field.path(), Optional.of(values.designed(field.valuePath(), designed)))));
      }
      return new ExampleRequest(parameters.nominalValuesWith(field.path(), designed, values), nominalBody(values));
   }

   /** Its scalar parameters, then the scalar fields of its body. */
   List<RequestField> fields() {
      return Stream.concat(parameters.fields().stream(),
            body.stream().flatMap(schema -> schema.bodyFields(FieldPath.root()).stream())).toList();
   }

   /** The scalar fields of its body a request always carries (E2.16). */
   List<RequestField> requiredBodyFields() {
      return body.stream().flatMap(schema -> schema.requiredBodyFields(FieldPath.root()).stream()).toList();
   }

   /**
    * A note {@code OutsideContract} for each scalar parameter, then each scalar
    * field of the body, whose schema rejects the scenario value naming it, matched
    * by normalized name as the Gherkin source gives it its value (E1.3).
    */
   List<ValueNote> rejected(SequencedMap<String, String> cells) {
      return fields().stream().filter(field -> field.rejects(cells))
            .map(field -> new ValueNote(field.valuePath(), ValueNote.OUTSIDE_CONTRACT)).toList();
   }

   private Optional<ExampleValue> nominalBody(ExampleValues values) {
      return body.flatMap(values::requestBody);
   }
}
