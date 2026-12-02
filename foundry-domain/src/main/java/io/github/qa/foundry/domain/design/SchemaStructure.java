package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/** The shape of a schema: its type and its members. */
public record SchemaStructure(SchemaType type, SchemaMembers members) {
   Optional<ExampleValue> nominalValue() {
      if (type.isObject()) {
         return Optional.of(members.nominalObject());
      }
      if (type.isArray()) {
         return Optional.of(members.nominalArray());
      }
      return Optional.empty();
   }

   ExampleValue objectWith(FieldPath path, ExampleValue value) {
      return members.objectWith(path, value);
   }

   List<RequestField> bodyFields(FieldPath path) {
      return type.isObject() ? members.bodyFields(path) : List.of();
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
