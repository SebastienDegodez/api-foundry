package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Optional;

/**
 * What a contract declares about a number: its minimum and maximum, each
 * optionally exclusive, and the step its values are a multiple of.
 */
public record NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum,
      Optional<BigDecimal> multipleOf) {
   public static NumericRange none() {
      return new NumericRange(Optional.empty(), Optional.empty(), Optional.empty());
   }
}
