package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;

/** A declared minimum or maximum, and whether the bound itself is excluded. */
public record NumericBound(BigDecimal value, boolean exclusive) {
   public static NumericBound inclusive(BigDecimal value) {
      return new NumericBound(value, false);
   }
}
