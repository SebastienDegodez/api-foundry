package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Whether an observed value is shaped as personal data (E4.7, §11 Données): raw
 * traffic never reaches the team folder, so such a value never enriches a
 * dictionary. An e-mail address; a card number, 12 to 19 digits, spaces, dots,
 * slashes or dashes between them, that passes the Luhn check
 * ({@code 4111.1111.1111.1111}); an IBAN that passes its mod-97 check; a phone
 * number, international ({@code +33 6 12 34 56 78}, {@code 0033…}), national
 * with a trunk {@code 0} ({@code 06 12 34 56 78}, {@code 030/1234567}) or North
 * American with its separators ({@code (555) 123-4567}, {@code 555.123.4567}).
 * Ten bare digits are not taken for a North American number: about two in three
 * ten-digit codes (an order or an account number) have its shape, so they stay
 * proposable; a bare national number begins with its trunk {@code 0}. Only
 * Foundry's own fixed expressions read the value.
 */
final class PersonalValues {
   private static final Pattern EMAIL = Pattern.compile("[^@\\s]+@[^@\\s]+");
   private static final Pattern CARD = Pattern.compile("\\d(?:[ ./-]?\\d){11,18}");
   private static final Pattern IBAN = Pattern.compile("[A-Z]{2}\\d{2}(?: ?[A-Z0-9]){11,30}", Pattern.CASE_INSENSITIVE);
   private static final Pattern PHONE = Pattern.compile("(?:\\+|00)[1-9](?:[ ./()-]{0,2}\\d){6,14}"
         + "|0[1-9](?:[ ./-]?\\d){7,11}|\\(\\d{3}\\) ?\\d{3}[ ./-]?\\d{4}|\\d{3}[ ./-]\\d{3}[ ./-]\\d{4}");
   private static final int MODULUS = 97;

   private PersonalValues() {
   }

   static boolean holds(String value) {
      return EMAIL.matcher(value).matches() || PHONE.matcher(value).matches() || isCard(value) || isIban(value);
   }

   private static boolean isCard(String value) {
      return CARD.matcher(value).matches() && passesLuhn(value.replaceAll("[ ./-]", ""));
   }

   private static boolean passesLuhn(String digits) {
      int length = digits.length();
      return IntStream.range(0, length)
            .map(position -> luhnDigit(Character.digit(digits.charAt(length - 1 - position), 10), position)).sum()
            % 10 == 0;
   }

   private static int luhnDigit(int digit, int position) {
      int weighted = digit * (1 + position % 2);
      return weighted - 9 * (weighted / 10);
   }

   private static boolean isIban(String value) {
      if (!IBAN.matcher(value).matches()) {
         return false;
      }
      String compact = value.replace(" ", "").toUpperCase(Locale.ROOT);
      return (compact.substring(4) + compact.substring(0, 4)).chars().map(character -> Character.digit(character, 36))
            .reduce(0, (rest, digit) -> (rest * (digit < 10 ? 10 : 100) + digit) % MODULUS) == 1;
   }
}
