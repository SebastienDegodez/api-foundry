package io.github.qa.foundry.domain.design;

import java.util.Locale;

/**
 * The name of a flow, or a name that binds one (E2.4, §14): a service name as
 * observed ({@code api-pastry}), an API name, a Microcks label or a mapping
 * line. Names are compared by their {@link #key()}, computed once, as text: no
 * pattern is ever run on an observed name (§11 Données).
 */
public final class FlowName {
   private static final char SEPARATOR = '-';

   private final String value;
   private final String key;

   public FlowName(String value) {
      this.value = value;
      this.key = keyOf(value);
   }

   /** The name as given. */
   public String value() {
      return value;
   }

   /**
    * The name in lower case, every run of characters other than letters and digits
    * read as one {@code -}: {@code API Pastry}, {@code API_Pastry} and
    * {@code api-pastry} all read {@code api-pastry}.
    */
   public String key() {
      return key;
   }

   /** Whether both names read the same key. */
   public boolean sameAs(FlowName other) {
      return key.equals(other.key);
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof FlowName same && value.equals(same.value);
   }

   @Override
   public int hashCode() {
      return value.hashCode();
   }

   @Override
   public String toString() {
      return value;
   }

   /** Computed character by character. */
   private static String keyOf(String value) {
      StringBuilder key = new StringBuilder();
      value.strip().toLowerCase(Locale.ROOT).codePoints().forEach(character -> append(key, character));
      return key.toString();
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
