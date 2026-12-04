package io.github.qa.foundry.domain.design;

/**
 * A scalar field a contract declares for an operation, and the side of the call
 * it is read from (E2.16): a parameter or a property of the request body, a
 * property of the response body.
 */
record ObservedField(CallSide side, RequestField field) {
   /** The partition of the value the call carries for this field. */
   FieldPartition partitionIn(ObservedValues values) {
      if (field.isInBody()) {
         return FieldPartition.of(field.schema(), values.body(side).at(field.path()));
      }
      return FieldPartition.ofText(field.schema(), values.parameter(field.path().text()));
   }

   /**
    * The note of a candidate whose value of this field the contract does not
    * allow.
    */
   ValueNote outsideNote() {
      return new ValueNote(side.pathOf(field), ValueNote.OUTSIDE_CONTRACT);
   }
}
