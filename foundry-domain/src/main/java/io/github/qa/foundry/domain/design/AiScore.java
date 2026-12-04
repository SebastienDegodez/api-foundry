package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.math.RoundingMode;

/**
 * The score of one AI call (§11 Audit): how many of the gaps asked got an
 * answer the field's schema accepted, out of the gaps asked. Built by
 * {@link ValueGaps}.
 */
public record AiScore(int accepted, int asked) {
   private static final BigDecimal NONE = BigDecimal.ZERO.setScale(2);

   /**
    * The score with two decimals, rounded half up: {@code 0.64} for 16 of 25;
    * {@code 0.00} when nothing was asked.
    */
   public String text() {
      return ratio().toPlainString();
   }

   private BigDecimal ratio() {
      if (asked <= 0) {
         return NONE;
      }
      return BigDecimal.valueOf(accepted).divide(BigDecimal.valueOf(asked), 2, RoundingMode.HALF_UP);
   }
}
