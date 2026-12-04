package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Optional;

/**
 * Two scalar values as an example writes them: the same text, or the same
 * number however written ({@code 42.5} and {@code 42.50}).
 */
final class ScalarText {
   private ScalarText() {
   }

   static boolean same(String expected, String answered) {
      if (answered == null) {
         return false;
      }
      return expected.equals(answered) || number(expected)
            .flatMap(left -> number(answered).map(right -> left.compareTo(right) == 0)).orElse(false);
   }

   private static Optional<BigDecimal> number(String text) {
      try {
         return Optional.of(new BigDecimal(text.strip()));
      } catch (NumberFormatException notANumber) {
         return Optional.empty();
      }
   }
}
