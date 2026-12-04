package io.github.qa.foundry.domain.design;

import java.util.Locale;

/**
 * The name of a flow, or a name that binds one (E2.4, §14): a service name as
 * observed ({@code api-pastry}), an API name, a Microcks label or a mapping
 * line. Names are compared by their {@link #key()}, as text: no pattern is ever
 * run on an observed name (§11 Données).
 */
public record FlowName(String value) {
   private static final char SEPARATOR = '-';

   /**
    * The name in lower case, every run of characters other than letters and digits
    * read as one {@code -}: {@code API Pastry}, {@code API_Pastry} and
    * {@code api-pastry} all read {@code api-pastry}. Computed character by
    * character.
    */
   public String key() {
      StringBuilder key = new StringBuilder();
      value.strip().toLowerCase(Locale.ROOT).codePoints().forEach(character -> append(key, character));
      return key.toString();
   }

   /** Whether both names read the same key. */
   public boolean sameAs(FlowName other) {
      return key().equals(other.key());
   }

   private static void append(StringBuilder key, int character) {
      if (Character.isLetterOrDigit(character)) {
         key.appendCodePoint(character);
         return;
      }
      if (key.isEmpty() || key.charAt(key.length() - 1) != SEPARATOR) {
         key.append(SEPARATOR);
      }
   }
}
