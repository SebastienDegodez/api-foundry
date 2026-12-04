package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;

/**
 * What a contract declares about a number: its bounds, a minimum and a maximum,
 * each optional and optionally exclusive, and the step its values are a
 * multiple of.
 */
public record NumericRange(NumericBounds bounds, Optional<BigDecimal> multipleOf) {
   public NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum,
         Optional<BigDecimal> multipleOf) {
      this(new NumericBounds(minimum, maximum), multipleOf);
   }

   /** A range without {@code multipleOf}. */
   public NumericRange(Optional<NumericBound> minimum, Optional<NumericBound> maximum) {
      this(minimum, maximum, Optional.empty());
   }

   public static NumericRange none() {
      return new NumericRange(Optional.empty(), Optional.empty());
   }

   public Optional<NumericBound> minimum() {
      return bounds.minimum();
   }

   public Optional<NumericBound> maximum() {
      return bounds.maximum();
   }

   /** Whether the number is a multiple of its declared {@code multipleOf}. */
   boolean isMultiple(BigDecimal number) {
      return multipleOf.filter(step -> step.signum() > 0).map(step -> number.remainder(step).signum() == 0)
            .orElse(true);
   }

   /** Whether the number is within its bounds. */
   boolean admits(BigDecimal number) {
      return bounds.admits(number);
   }

   /**
    * Each declared bound's boundary values, the minimum's first; a valid value the
    * other bound excludes (bounds a step or less apart) is left out, so no value
    * is both valid and invalid.
    */
   List<DesignedValue> boundaryValues() {
      return bounds.boundaryValues();
   }
}
