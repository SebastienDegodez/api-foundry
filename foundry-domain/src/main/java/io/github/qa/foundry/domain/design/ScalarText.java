package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.util.Optional;
import java.util.regex.Pattern;

/**
 * Two scalar values as an example writes them: the same text, or the same
 * number however written ({@code 42.5} and {@code 42.50}), each written as a
 * JSON number is: a text no JSON number writes ({@code 007}, {@code +7},
 * {@code 7.}, {@code  7}) is a text, the same only when written the same, so
 * that a code or a postal code is never read as a number.
 */
final class ScalarText {
   private static final Pattern JSON_NUMBER = Pattern
         .compile("-?+(?:0|[1-9][0-9]*+)(?:\\.[0-9]++)?+(?:[eE][+-]?+[0-9]++)?+");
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
      if (!JSON_NUMBER.matcher(text).matches()) {
         return Optional.empty();
      }
      try {
         return Optional.of(new BigDecimal(text));
      } catch (NumberFormatException notANumber) {
         return Optional.empty();
      }
   }
}
