package io.github.qa.foundry.domain.design;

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

   boolean isNumeric() {
      return type.isNumeric();
   }

   /** The violations of the field's own constraints. */
   Stream<ConstraintViolation> ownViolations(FieldPath field) {
      return type.violations(field);
   }

   /** The violations of the constraints of its properties. */
   Stream<ConstraintViolation> memberViolations(FieldPath field) {
      return members.violations(field);
   }
}
