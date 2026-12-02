package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * One violation of a constraint of the request body (E1.17): the field, and the
 * constraint with the violating value, or none when the field is omitted
 * ({@code required}).
 */
public record ConstraintViolation(FieldPath field, ViolatingValue violating) {
   static ConstraintViolation replacing(FieldPath field, Constraint constraint, ExampleValue value) {
      return new ConstraintViolation(field, new ViolatingValue(constraint, Optional.of(value)));
   }

   static ConstraintViolation omitting(FieldPath field) {
      return new ConstraintViolation(field, new ViolatingValue(Constraint.REQUIRED, Optional.empty()));
   }

   /**
    * The name of its negative example: {@code negative-<constraint>-<field>}, or
    * {@code negative-<constraint>} for the body itself.
    */
   ExampleName exampleName() {
      String name = "negative-" + violating.constraintText();
      return new ExampleName(field.isRoot() ? name : name + "-" + field.text());
   }

   /** The traces of a negative example: none for the field it violates. */
   ValueTraces keptFrom(ValueTraces traces) {
      return traces.without(field.inRequestBody());
   }

   /** The body of the negative example, from the nominal body. */
   Optional<ExampleValue> applyTo(Optional<ExampleValue> nominalBody) {
      if (field.isRoot()) {
         return violating.value();
      }
      return Optional.of(nominalBody.orElse(ExampleValue.EMPTY_OBJECT).replaced(field, violating.value()));
   }
}
