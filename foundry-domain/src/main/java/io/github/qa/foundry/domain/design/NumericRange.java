package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The declared minimum and maximum of a number, each optional. */
public record NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum) {
   public static NumericRange none() {
      return new NumericRange(Optional.empty(), Optional.empty());
   }
}
