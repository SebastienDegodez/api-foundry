package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.List;

/**
 * A declared minimum or maximum, inclusive or exclusive. Its step is one unit
 * of its last decimal: 0.01 for 999.99, 1 for 10.
 */
public record NumericBound(BigDecimal value, boolean exclusive) {
   public static NumericBound inclusive(BigDecimal value) {
      return new NumericBound(value, false);
   }

   /**
    * As a minimum: the first valid value (the bound, or one step above an
    * exclusive bound) and the last invalid one (one step below, or the bound).
    */
   List<DesignedValue> asMinimum() {
      return exclusive
            ? List.of(number(value.add(step()), true), number(value, false))
            : List.of(number(value, true), number(value.subtract(step()), false));
   }

   /**
    * As a maximum: the last valid value (the bound, or one step below an exclusive
    * bound) and the first invalid one (one step above, or the bound).
    */
   List<DesignedValue> asMaximum() {
      return exclusive
            ? List.of(number(value.subtract(step()), true), number(value, false))
            : List.of(number(value, true), number(value.add(step()), false));
   }

   /** Whether a number is not below this bound, as a minimum. */
   boolean admitsAsMinimum(BigDecimal number) {
      int comparison = number.compareTo(value);
      return exclusive ? comparison > 0 : comparison >= 0;
   }

   /** Whether a number is not above this bound, as a maximum. */
   boolean admitsAsMaximum(BigDecimal number) {
      int comparison = number.compareTo(value);
      return exclusive ? comparison < 0 : comparison <= 0;
   }

   private BigDecimal step() {
      return BigDecimal.ONE.movePointLeft(Math.max(0, value.scale()));
   }

   private static DesignedValue number(BigDecimal number, boolean valid) {
      return DesignedValue.of(new ExampleValue(number.toPlainString()), valid);
   }
}
