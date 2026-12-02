package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The language and country of a team space that the name, postal code, phone,
 * country and currency generators follow (PRD §9): {@code fr} is France,
 * {@code en} the United States.
 */
public enum ValueLanguage {
   FR("FR", "EUR", List.of("Léa", "Hugo", "Chloé", "Louis", "Emma", "Gabriel", "Manon", "Jules", "Camille", "Arthur"),
         List.of("Durand", "Martin", "Bernard", "Petit", "Moreau", "Lefèvre", "Garnier", "Roux", "Fournier",
               "Girard")), EN("US", "USD",
                     List.of("Emma", "Oliver", "Ava", "Noah", "Mia", "Liam", "Grace", "Ethan", "Chloe", "Henry"),
                     List.of("Smith", "Johnson", "Brown", "Taylor", "Walker", "Wright", "Harris", "Clarke", "Turner",
                           "Parker"));

   private final String country;
   private final String currency;
   private final List<String> firstNames;
   private final List<String> lastNames;

   ValueLanguage(String country, String currency, List<String> firstNames, List<String> lastNames) {
      this.country = country;
      this.currency = currency;
      this.firstNames = firstNames;
      this.lastNames = lastNames;
   }

   /** The language a team space names: {@code fr} is French, any other English. */
   public static ValueLanguage of(String code) {
      return "fr".equals(code) ? FR : EN;
   }

   String country() {
      return country;
   }

   String currency() {
      return currency;
   }

   List<String> firstNames() {
      return firstNames;
   }

   List<String> lastNames() {
      return lastNames;
   }
}
