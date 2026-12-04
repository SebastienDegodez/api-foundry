package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * A scalar field a contract declares for an operation, and the side of the call
 * it is read from (E2.16): a parameter or a property of the request body, a
 * property of the response body.
 */
record ObservedField(CallSide side, RequestField field) {
   /** The value the call carries for this field, if it carries one. */
   FieldReading readIn(ObservedValues values) {
      if (field.isInBody()) {
         return new FieldReading(this, values.body(side).at(field.path()));
      }
      return new FieldReading(this, values.parameter(field.path().text()));
   }

   /** The partition of a value this field took, or of its absence. */
   FieldPartition partitionOf(Optional<ExampleValue> value) {
      if (field.isInBody()) {
         return FieldPartition.of(field.schema(), value);
      }
      return FieldPartition.ofText(field.schema(), value);
   }

   /**
    * Where the field sits in an example: {@code request.parameters.name},
    * {@code request.body.quantity}, {@code response.body.size}.
    */
   ValuePath path() {
      return side.pathOf(field);
   }

   /**
    * The note of a candidate whose value of this field the contract does not
    * allow.
    */
   ValueNote outsideNote() {
      return new ValueNote(path(), ValueNote.OUTSIDE_CONTRACT);
   }

   /** Whether it is a property of the response body (E2.14). */
   boolean isInResponse() {
      return side == CallSide.RESPONSE;
   }

   /** The schema the contract declares for it. */
   SchemaSpec schema() {
      return field.schema();
   }

   /** Whether it is a property of a body, request or response (E2.15). */
   boolean isInBody() {
      return field.isInBody();
   }

   /**
    * What the value resolution of PRD §9 is asked about for this field of that
    * operation: its path, its name and its schema (E2.15).
    */
   ValueField valueField(OperationKey operation) {
      return new ValueField(operation, path(), field.path().last(), field.schema(), Optional.empty());
   }

   /**
    * The candidate with this field set to that value, traced to its origin, in
    * place of the value and the notes it had (E2.14, E2.15).
    */
   Example rewritten(Example candidate, ResolvedValue value) {
      return candidate.rewritten(side.rewritten(candidate.exchange(), field.path(), value.value()),
            new ValueTrace(path(), value));
   }
}
