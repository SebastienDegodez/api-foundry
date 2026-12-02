package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Locale;
import java.util.Random;

/**
 * The language and country of a team space that the name, postal code, phone,
 * country and currency generators follow (PRD §9): {@code fr} is France,
 * {@code en} the United States.
 */
public enum ValueLanguage {
   FR(new CountryCodes("FR", "EUR"),
         new PersonNames(
               List.of("Léa", "Hugo", "Chloé", "Louis", "Emma", "Gabriel", "Manon", "Jules", "Camille", "Arthur"),
               List.of("Durand", "Martin", "Bernard", "Petit", "Moreau", "Lefèvre", "Garnier", "Roux", "Fournier",
                     "Girard"))) {
      /** The fictitious range 01 99 00 of the ARCEP. */
      @Override
      String phone(Random random) {
         return String.format(Locale.ROOT, "+33 1 99 00 %02d %02d", random.nextInt(100), random.nextInt(100));
      }

      /** A department from 01 to 95, Corsica (20) left out, then three digits. */
      @Override
      String postalCode(Random random) {
         int department = 1 + random.nextInt(94);
         return String.format(Locale.ROOT, "%02d%03d", department >= 20 ? department + 1 : department,
               random.nextInt(1000));
      }
   },
   EN(new CountryCodes("US", "USD"), new PersonNames(
         List.of("Emma", "Oliver", "Ava", "Noah", "Mia", "Liam", "Grace", "Ethan", "Chloe", "Henry"),
         List.of("Smith", "Johnson", "Brown", "Taylor", "Walker", "Wright", "Harris", "Clarke", "Turner", "Parker"))) {
      /** The fictitious range 555-0100 to 555-0199. */
      @Override
      String phone(Random random) {
         return String.format(Locale.ROOT, "+1 202 555 01%02d", random.nextInt(100));
      }

      @Override
      String postalCode(Random random) {
         return String.format(Locale.ROOT, "%05d", 10000 + random.nextInt(90000));
      }
   };

   private final CountryCodes codes;
   private final PersonNames names;

   ValueLanguage(CountryCodes codes, PersonNames names) {
      this.codes = codes;
      this.names = names;
   }

   /** The language a team space names: {@code fr} is French, any other English. */
   public static ValueLanguage of(String code) {
      return "fr".equals(code) ? FR : EN;
   }

   abstract String phone(Random random);

   abstract String postalCode(Random random);

   PersonNames names() {
      return names;
   }

   String country() {
      return codes.country();
   }

   String currency() {
      return codes.currency();
   }

   /** The ISO codes of a country and of its currency. */
   private record CountryCodes(String country, String currency) {
   }
}
