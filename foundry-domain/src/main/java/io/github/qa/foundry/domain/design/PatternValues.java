package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.Random;
import java.util.regex.Pattern;
import java.util.regex.PatternSyntaxException;

/**
 * A text that matches a declared pattern ({@code ORD-104233} for
 * {@code ^ORD-[0-9]{6}$}, PRD §9). Reads the common part of the regular
 * expressions ({@link PatternParser}); anything else (look-around,
 * back-reference, {@code \b}, {@code \p}) gives no value, as does a text the
 * pattern would not find.
 */
final class PatternValues {
   private PatternValues() {
   }

   static Optional<String> matching(String pattern, Random random) {
      try {
         StringBuilder text = new StringBuilder();
         new PatternParser(new PatternCursor(pattern), random).parse().write(text);
         return Optional.of(text.toString()).filter(value -> Pattern.compile(pattern).matcher(value).find());
      } catch (UnsupportedPattern | PatternSyntaxException | NumberFormatException
            | IndexOutOfBoundsException unsupported) {
         return Optional.empty();
      }
   }
}
