package io.github.qa.foundry.domain.design;

import java.util.List;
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

   List<RequestField> bodyFields(FieldPath path) {
      return type.isObject() ? members.bodyFields(path) : List.of();
   }

   /** The scalar fields an object of this structure always carries. */
   List<RequestField> requiredBodyFields(FieldPath path) {
      return type.isObject() ? members.requiredBodyFields(path) : List.of();
   }

   boolean isScalar() {
      return !type.isObject() && !type.isArray();
   }

   boolean isNumeric() {
      return type.isNumeric();
   }

   /** The violations of its type and format. */
   Stream<ConstraintViolation> ownViolations(FieldPath field) {
      return type.violations(field);
   }

   /** The violations of the constraints of its properties. */
   Stream<ConstraintViolation> memberViolations(FieldPath field) {
      return members.violations(field);
   }
}
