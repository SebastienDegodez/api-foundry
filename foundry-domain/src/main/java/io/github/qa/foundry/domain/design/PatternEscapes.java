package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The escapes of a pattern: the classes {@code \d \w \s} and the literal
 * characters; any other escaped letter or digit is not read.
 */
final class PatternEscapes {
   static final String DIGITS = "0123456789";
   static final String WORD = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_";
   static final String ALPHANUMERIC = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

   private PatternEscapes() {
   }

   /** The characters of an escaped class: {@code \d}, {@code \w}, {@code \s}. */
   static Optional<String> predefined(char escaped) {
      return switch (escaped) {
         case 'd' -> Optional.of(DIGITS);
         case 'w' -> Optional.of(WORD);
         case 's' -> Optional.of(" ");
         default -> Optional.empty();
      };
   }

   /** The character an escape stands for: {@code \t}, {@code \n} or a symbol. */
   static char literal(char escaped) {
      if (!Character.isLetterOrDigit(escaped)) {
         return escaped;
      }
      return switch (escaped) {
         case 't' -> '\t';
         case 'n' -> '\n';
         default -> throw new UnsupportedPattern();
      };
   }
}
