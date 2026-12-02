package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * What a contract declares about a number: its minimum and maximum, each
 * optional and optionally exclusive, and the step its values are a multiple of.
 */
public record NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum,
      Optional<BigDecimal> multipleOf) {
   /** A range without {@code multipleOf}. */
   public NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum) {
      this(minimum, maximum, Optional.empty());
   }

   public static NumericRange none() {
      return new NumericRange(Optional.empty(), Optional.empty());
   }

   /**
    * Each declared bound's boundary values, the minimum's first; a valid value the
    * other bound excludes (bounds a step or less apart) is left out, so no value
    * is both valid and invalid.
    */
   List<DesignedValue> boundaryValues() {
      return Stream
            .concat(minimum.stream().flatMap(bound -> bound.asMinimum().stream()),
                  maximum.stream().flatMap(bound -> bound.asMaximum().stream()))
            .filter(value -> !value.valid() || admits(new BigDecimal(value.value().json()))).toList();
   }

   private boolean admits(BigDecimal number) {
      return minimum.map(bound -> bound.admitsAsMinimum(number)).orElse(true)
            && maximum.map(bound -> bound.admitsAsMaximum(number)).orElse(true);
   }
}
