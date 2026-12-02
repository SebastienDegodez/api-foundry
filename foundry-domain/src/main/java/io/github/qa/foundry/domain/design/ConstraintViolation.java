package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * One violation of a constraint of the request body (E1.17): the field, the
 * constraint, and the violating value, or none when the field is omitted
 * ({@code required}).
 */
public record ConstraintViolation(FieldPath field, Constraint constraint, Optional<ExampleValue> value) {
   static ConstraintViolation replacing(FieldPath field, Constraint constraint, ExampleValue value) {
      return new ConstraintViolation(field, constraint, Optional.of(value));
   }

   static ConstraintViolation omitting(FieldPath field) {
      return new ConstraintViolation(field, Constraint.REQUIRED, Optional.empty());
   }

   /**
    * The name of its negative example: {@code negative-<constraint>-<field>}, or
    * {@code negative-<constraint>} for the body itself.
    */
   ExampleName exampleName() {
      String name = "negative-" + constraint.text();
      return new ExampleName(field.isRoot() ? name : name + "-" + field.text());
   }

   /** The traces of a negative example: none for the field it violates. */
   ValueTraces keptFrom(ValueTraces traces) {
      return traces.without(field.inRequestBody());
   }

   /** The body of the negative example, from the nominal body. */
   Optional<ExampleValue> applyTo(Optional<ExampleValue> nominalBody) {
      if (field.isRoot()) {
         return value;
      }
      return Optional.of(nominalBody.orElse(ExampleValue.EMPTY_OBJECT).replaced(field, value));
   }
}
