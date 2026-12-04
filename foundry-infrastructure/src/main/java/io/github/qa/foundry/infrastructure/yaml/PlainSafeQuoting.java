package io.github.qa.foundry.infrastructure.yaml;

import com.fasterxml.jackson.dataformat.yaml.util.StringQuotingChecker;
import java.util.Arrays;
import java.util.Locale;
import java.util.Set;

/**
 * Quotes every name and every text of a generated document but those YAML reads
 * back as the same text whatever the reader: a letter or {@code _}, then
 * letters, digits, {@code _}, {@code .} or {@code -}, and not a word some
 * reader takes for a boolean or {@code null}; or a version of three numbers or
 * more, {@code 3.1.0}, which no reader takes for a number. A name taken from
 * traffic ({@code <<}, {@code 2024-01-01}, {@code 1_000}, {@code &a},
 * {@code yes}) so stays a name: never a merge key, a date, a number, an anchor
 * or a boolean.
 */
final class PlainSafeQuoting extends StringQuotingChecker {
   private static final long serialVersionUID = 1L;
   private static final Set<String> WORDS = Set.of("y", "n", "yes", "no", "on", "off", "true", "false", "null");

   @Override
   public boolean needToQuoteName(String name) {
      return !plain(name);
   }

   @Override
   public boolean needToQuoteValue(String value) {
      return !plain(value);
   }

   static boolean plain(String text) {
      return word(text) || version(text);
   }

   private static boolean word(String text) {
      return !text.isEmpty() && start(text.charAt(0)) && text.chars().allMatch(PlainSafeQuoting::rest)
            && !WORDS.contains(text.toLowerCase(Locale.ROOT));
   }

   /**
    * {@code 3.1.0}: digits, at least two dots, none at an end nor twice in a row.
    */
   private static boolean version(String text) {
      String[] numbers = text.split("\\.", -1);
      return numbers.length >= 3 && Arrays.stream(numbers).allMatch(
            number -> !number.isEmpty() && number.chars().allMatch(character -> character >= '0' && character <= '9'));
   }

   private static boolean start(int character) {
      return character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z' || character == '_';
   }

   private static boolean rest(int character) {
      return start(character) || character >= '0' && character <= '9' || character == '.' || character == '-';
   }
}
