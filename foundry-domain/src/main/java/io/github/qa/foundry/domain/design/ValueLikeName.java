package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.function.Function;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Whether a name observed in traffic reads as a value rather than as a name
 * (§11 Données): a body keyed by emails, ids or keys, a query that carries a
 * token as its name. Such a name is never written in a document. It reads as a
 * value when it is an email, a UUID, a date, a number ({@code 1042},
 * {@code C-1042}), an AWS access key, starts as a known key or token does
 * ({@code sk_live_}, {@code ghp_}, {@code eyJ}…), is a long run of hexadecimal
 * digits, or a long token of high entropy that changes between lower case,
 * upper case and digits at most characters. A name of words and versions
 * ({@code x509}, {@code h264}, {@code fy2024},
 * {@code iso3166Alpha2CountryCode}) stays a name. Read character by character,
 * by Foundry's own rules: no pattern of a contract ever runs on it.
 */
final class ValueLikeName {
   private static final List<String> SECRET_PREFIXES = List.of("sk_live_", "sk_test_", "rk_live_", "rk_test_",
         "pk_live_", "pk_test_", "ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_", "xoxa-", "xoxb-", "xoxp-",
         "xoxr-", "xoxs-");
   private static final List<String> KEY_PREFIXES = List.of("AIza", "eyJ");
   private static final List<String> AWS_PREFIXES = List.of("AKIA", "ASIA");
   private static final int AWS_LENGTH = 20;
   private static final int NUMBER_DIGITS = 4;
   private static final int KEY_LENGTH = 12;
   private static final int HEXADECIMAL_LENGTH = 12;
   private static final int UUID_LENGTH = 36;
   private static final List<Integer> UUID_DASHES = List.of(8, 13, 18, 23);
   private static final int TOKEN_LENGTH = 20;
   private static final double TOKEN_ENTROPY = 4.0;
   private static final int TOKEN_DIGITS = 3;
   private static final String HEXADECIMAL = "0123456789abcdef";
   private static final int BASE36_LENGTH = 16;
   private static final int BASE36_DIGITS = 4;
   private static final int BASE36_LONGEST_WORD = 5;
   private static final double BASE36_ENTROPY = 3.5;

   private ValueLikeName() {
   }

   static boolean reads(String name) {
      return email(name) || uuid(name) || date(name) || number(name) || secret(name) || aws(name) || hexadecimal(name)
            || token(name) || base36(name);
   }

   private static boolean email(String name) {
      int at = name.indexOf('@');
      return at > 0 && name.indexOf('.', at) > at + 1;
   }

   private static boolean uuid(String name) {
      String lower = name.toLowerCase(Locale.ROOT);
      return name.length() == UUID_LENGTH && UUID_DASHES.stream().allMatch(index -> lower.charAt(index) == '-') && lower
            .chars().filter(character -> character != '-').allMatch(character -> HEXADECIMAL.indexOf(character) >= 0);
   }

   /** {@code 2024-01-31}, at its start. */
   private static boolean date(String name) {
      return name.length() >= 10 && digits(name.substring(0, 4)) && name.charAt(4) == '-'
            && digits(name.substring(5, 7)) && name.charAt(7) == '-' && digits(name.substring(8, 10));
   }

   private static boolean digits(String text) {
      return text.chars().allMatch(ValueLikeName::digit);
   }

   private static boolean digit(int character) {
      return character >= '0' && character <= '9';
   }

   /**
    * At least {@value #NUMBER_DIGITS} digits, more than half of its characters,
    * and not a word followed by its digits: {@code 1042}, {@code C-1042},
    * {@code INV-2024-001}, never {@code fy2024}.
    */
   private static boolean number(String name) {
      long digits = name.chars().filter(ValueLikeName::digit).count();
      return digits >= NUMBER_DIGITS && digits * 2 > name.length() && !wordThenDigits(name);
   }

   /** Two letters or more, then only digits: {@code fy2024}, {@code abc1234}. */
   private static boolean wordThenDigits(String name) {
      int letters = (int) name.chars().takeWhile(Character::isLetter).count();
      return letters >= 2 && digits(name.substring(letters));
   }

   /** {@code AKIA} or {@code ASIA}, then 16 upper case letters or digits. */
   private static boolean aws(String name) {
      return name.length() == AWS_LENGTH && AWS_PREFIXES.stream().anyMatch(name::startsWith)
            && name.substring(AWS_PREFIXES.getFirst().length()).chars()
                  .allMatch(character -> digit(character) || character >= 'A' && character <= 'Z');
   }

   private static boolean secret(String name) {
      return SECRET_PREFIXES.stream().anyMatch(name.toLowerCase(Locale.ROOT)::startsWith)
            || name.length() >= KEY_LENGTH && KEY_PREFIXES.stream().anyMatch(name::startsWith);
   }

   private static boolean hexadecimal(String name) {
      String lower = name.toLowerCase(Locale.ROOT);
      return name.length() >= HEXADECIMAL_LENGTH
            && lower.chars().allMatch(character -> HEXADECIMAL.indexOf(character) >= 0)
            && lower.chars().anyMatch(ValueLikeName::digit);
   }

   /**
    * At least {@value #TOKEN_LENGTH} characters, {@value #TOKEN_DIGITS} digits,
    * spread as a random key's, and changing between lower case, upper case and
    * digits at half of its characters at least, where a camel case name changes
    * only between its words.
    */
   private static boolean token(String name) {
      return name.length() >= TOKEN_LENGTH && name.chars().filter(ValueLikeName::digit).count() >= TOKEN_DIGITS
            && entropy(name) >= TOKEN_ENTROPY && changes(name) * 2 >= name.length();
   }

   /**
    * At least {@value #BASE36_LENGTH} lower case letters and digits, at least
    * {@value #BASE36_DIGITS} of them digits, no run of more than
    * {@value #BASE36_LONGEST_WORD} letters, spread as a random key's: a lower case
    * key ({@code a8f3k2l9q0w7e5r1}) changes class too seldom to read as a token,
    * while a name of words ({@code sha256withrsaencryption}) runs longer words.
    */
   private static boolean base36(String name) {
      return name.length() >= BASE36_LENGTH
            && name.chars().allMatch(character -> digit(character) || character >= 'a' && character <= 'z')
            && name.chars().filter(ValueLikeName::digit).count() >= BASE36_DIGITS
            && longestWord(name) <= BASE36_LONGEST_WORD && entropy(name) >= BASE36_ENTROPY;
   }

   private static int longestWord(String name) {
      int longest = 0;
      int run = 0;
      for (char character : name.toCharArray()) {
         run = digit(character) ? 0 : run + 1;
         longest = Math.max(longest, run);
      }
      return longest;
   }

   /** How many times two characters in a row are of different classes. */
   private static long changes(String name) {
      return IntStream.range(1, name.length()).filter(index -> kind(name.charAt(index - 1)) != kind(name.charAt(index)))
            .count();
   }

   /** Its class: 0 a digit, 1 a lower case letter, 2 an upper case one, 3 else. */
   private static int kind(char character) {
      if (digit(character)) {
         return 0;
      }
      if (Character.isLowerCase(character)) {
         return 1;
      }
      return Character.isUpperCase(character) ? 2 : 3;
   }

   /** Shannon entropy, in bits per character. */
   private static double entropy(String name) {
      Map<Integer, Long> counts = name.chars().boxed()
            .collect(Collectors.groupingBy(Function.identity(), Collectors.counting()));
      return counts.values().stream().mapToDouble(count -> (double) count / name.length())
            .map(share -> -share * Math.log(share) / Math.log(2)).sum();
   }
}
