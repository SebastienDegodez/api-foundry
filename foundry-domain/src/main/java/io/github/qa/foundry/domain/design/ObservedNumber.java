package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Optional;

/**
 * A number an observed call carries, read as a {@link BigDecimal} only when it
 * is safe to (E2.16, §11 Données): at most {@value #LONGEST_NUMBER} characters,
 * an exponent {@code BigDecimal} can hold ({@code 1e9999999999} cannot) and a
 * scale within {@value #LARGEST_SCALE} either way, so that no comparison works
 * on a sender's billion-digit number. Any other is no number Foundry compares,
 * hence outside any bound or enumeration.
 */
final class ObservedNumber {
   static final int LONGEST_NUMBER = 64;
   static final int LARGEST_SCALE = 1_000;

   private ObservedNumber() {
   }

   static Optional<BigDecimal> of(ExampleValue value) {
      if (!value.isNumber() || value.json().length() > LONGEST_NUMBER) {
         return Optional.empty();
      }
      try {
         return Optional.of(new BigDecimal(value.json())).filter(number -> Math.abs(number.scale()) <= LARGEST_SCALE);
      } catch (NumberFormatException exponentOverflow) {
         return Optional.empty();
      }
   }
}
