package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The constraint a negative example violates and the value that violates it;
 * none when the field is omitted ({@code required}) (E1.17).
 */
public record ViolatingValue(Constraint constraint, Optional<ExampleValue> value) {
   /** The constraint as the example's name writes it. */
   String constraintText() {
      return constraint.text();
   }
}
