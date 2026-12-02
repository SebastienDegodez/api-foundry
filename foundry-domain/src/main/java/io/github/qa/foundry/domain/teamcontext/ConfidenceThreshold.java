package io.github.qa.foundry.domain.teamcontext;

import java.math.BigDecimal;

/**
 * The confidence threshold of a team (E4.3, E5.3): above it, an example may be
 * merged automatically when the team allows it. A decimal from 0 to 1 with at
 * most two decimals, written with two ({@code 0.90}); anything else is refused
 * with {@link ConfidenceThresholdInvalid}. {@code 0.80} when the configuration
 * names none.
 */
public record ConfidenceThreshold(BigDecimal value) {
   private static final int DECIMALS = 2;
   private static final ConfidenceThreshold DEFAULT = new ConfidenceThreshold(new BigDecimal("0.80"));

   public ConfidenceThreshold {
      if (value.signum() < 0 || value.compareTo(BigDecimal.ONE) > 0 || value.stripTrailingZeros().scale() > DECIMALS) {
         throw new ConfidenceThresholdInvalid(value.toPlainString());
      }
      value = value.setScale(DECIMALS);
   }

   /** The threshold of a configuration that names none. */
   public static ConfidenceThreshold unset() {
      return DEFAULT;
   }

   /** The threshold as written or typed ({@code 0.9}, {@code 0.90}). */
   public static ConfidenceThreshold written(String text) {
      try {
         return new ConfidenceThreshold(new BigDecimal(text.strip()));
      } catch (NumberFormatException notADecimal) {
         throw new ConfidenceThresholdInvalid(text);
      }
   }

   /** With two decimals: {@code 0.90}. */
   public String text() {
      return value.toPlainString();
   }
}
