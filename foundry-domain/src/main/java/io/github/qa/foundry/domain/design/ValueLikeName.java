package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * Whether a name observed in traffic reads as a value rather than as a name
 * (§11 Données): a body keyed by emails, ids or keys, a query that carries a
 * token as its name. Such a name is never written in a document. It reads as a
 * value when it is an email, a UUID, a date, mostly digits, starts as a known
 * key or token does ({@code AKIA}, {@code sk_live_}, {@code ghp_},
 * {@code eyJ}…), is a long run of hexadecimal digits, or a long token of high
 * entropy. Read character by character, by Foundry's own rules: no pattern of a
 * contract ever runs on it.
 */
final class ValueLikeName {
   private static final List<String> SECRET_PREFIXES = List.of("sk_live_", "sk_test_", "rk_live_", "rk_test_",
         "pk_live_", "pk_test_", "ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_", "xoxa-", "xoxb-", "xoxp-",
         "xoxr-", "xoxs-");
   private static final List<String> KEY_PREFIXES = List.of("AKIA", "ASIA", "AIza", "eyJ");
   private static final int KEY_LENGTH = 12;
   private static final int HEXADECIMAL_LENGTH = 12;
   private static final int UUID_LENGTH = 36;
   private static final List<Integer> UUID_DASHES = List.of(8, 13, 18, 23);
   private static final int TOKEN_LENGTH = 20;
   private static final double TOKEN_ENTROPY = 4.0;
   private static final int TOKEN_DIGITS = 3;
   private static final String HEXADECIMAL = "0123456789abcdef";

   private ValueLikeName() {
   }

   static boolean reads(String name) {
      return email(name) || uuid(name) || date(name) || mostlyDigits(name) || secret(name) || hexadecimal(name)
            || token(name);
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
    * More than half of its characters are digits: {@code 1042}, {@code C-1042}.
    */
   private static boolean mostlyDigits(String name) {
      return name.chars().filter(ValueLikeName::digit).count() * 2 > name.length();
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
    * spread as a random key's.
    */
   private static boolean token(String name) {
      return name.length() >= TOKEN_LENGTH && name.chars().filter(ValueLikeName::digit).count() >= TOKEN_DIGITS
            && entropy(name) >= TOKEN_ENTROPY;
   }

   /** Shannon entropy, in bits per character. */
   private static double entropy(String name) {
      Map<Integer, Long> counts = name.chars().boxed()
            .collect(Collectors.groupingBy(Function.identity(), Collectors.counting()));
      return counts.values().stream().mapToDouble(count -> (double) count / name.length())
            .map(share -> -share * Math.log(share) / Math.log(2)).sum();
   }
}
