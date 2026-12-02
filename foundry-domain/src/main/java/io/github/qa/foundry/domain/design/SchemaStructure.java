package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/** The shape of a schema: its type and its members. */
public record SchemaStructure(SchemaType type, SchemaMembers members) {
   /**
    * An object, or an array whose items have a schema: a value made of its
    * members' values.
    */
   boolean isComposite() {
      return type.isObject() || type.isArray() && members.items().isPresent();
   }

   boolean isNumeric() {
      return type.isNumeric();
   }

   /** The violations of the field's own type and format. */
   Stream<ConstraintViolation> ownViolations(FieldPath field) {
      return type.violations(field);
   }

   /** The violations of the constraints of its properties. */
   Stream<ConstraintViolation> memberViolations(FieldPath field) {
      return members.violations(field);
   }
}
