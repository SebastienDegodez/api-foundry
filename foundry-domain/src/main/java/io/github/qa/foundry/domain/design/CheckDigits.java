package io.github.qa.foundry.domain.design;

import java.math.BigInteger;
import java.util.Random;

/**
 * Identifiers whose check digits are valid: a French IBAN (mod 97, RIB key
 * included), a SIREN and a SIRET (Luhn key), written as PRD §9 shows them.
 */
final class CheckDigits {
   private static final String BANK = "30006";
   private static final String BRANCH = "00001";
   private static final BigInteger NINETY_SEVEN = BigInteger.valueOf(97);

   private CheckDigits() {
   }

   /** {@code FR76 3000 6000 0112 3456 7890 189}: valid RIB key and mod-97 key. */
   static String frenchIban(Random random) {
      String account = digits(random, 11);
      long ribKey = 97
            - (89L * Long.parseLong(BANK) + 15L * Long.parseLong(BRANCH) + 3L * Long.parseLong(account)) % 97;
      String bban = BANK + BRANCH + account + String.format("%02d", ribKey);
      // FR00 moved to the end, letters as numbers: F = 15, R = 27.
      int key = 98 - new BigInteger(bban + "152700").mod(NINETY_SEVEN).intValue();
      return grouped("FR" + String.format("%02d", key) + bban, 4);
   }

   /** {@code 123 456 782}: eight digits and their Luhn key. */
   static String siren(Random random) {
      return grouped(withLuhnKey(digits(random, 8)), 3);
   }

   /** {@code 123 456 782 00002}: a SIREN, four digits and the Luhn key of all. */
   static String siret(Random random) {
      String siren = withLuhnKey(digits(random, 8));
      return grouped(siren, 3) + " " + withLuhnKey(siren + digits(random, 4)).substring(9);
   }

   static String withLuhnKey(String digits) {
      return digits + (10 - luhnSum(digits + "0") % 10) % 10;
   }

   static int luhnSum(String digits) {
      int sum = 0;
      for (int index = 0; index < digits.length(); index++) {
         int digit = digits.charAt(digits.length() - 1 - index) - '0';
         int weighted = index % 2 == 1 ? digit * 2 : digit;
         sum += weighted > 9 ? weighted - 9 : weighted;
      }
      return sum;
   }

   private static String digits(Random random, int count) {
      StringBuilder digits = new StringBuilder();
      for (int index = 0; index < count; index++) {
         digits.append(random.nextInt(10));
      }
      return digits.toString();
   }

   private static String grouped(String text, int size) {
      StringBuilder grouped = new StringBuilder();
      for (int index = 0; index < text.length(); index += size) {
         if (index > 0) {
            grouped.append(' ');
         }
         grouped.append(text, index, Math.min(index + size, text.length()));
      }
      return grouped.toString();
   }
}
