package io.github.qa.foundry.domain.design;

import java.util.Arrays;

/**
 * The English plural endings {@code path.naming v1} turns into the singular
 * when it names a parameter after the word before it ({@code categories} →
 * {@code category}, {@code addresses} → {@code address}, {@code carts} →
 * {@code cart}); a word that ends with none stays as it is ({@code status},
 * {@code basis}).
 */
enum PluralEnding {
   IES("ies", "y"), SSES("sses", "ss"), XES("xes", "x"), CHES("ches", "ch"), SHES("shes", "sh"), SS("ss",
         "ss"), US("us", "us"), IS("is", "is"), S("s", "");

   private final String plural;
   private final String singular;

   PluralEnding(String plural, String singular) {
      this.plural = plural;
      this.singular = singular;
   }

   static String singularOf(String word) {
      return Arrays.stream(values()).filter(ending -> ending.endsLonger(word)).findFirst()
            .map(ending -> ending.replacedIn(word)).orElse(word);
   }

   private boolean endsLonger(String word) {
      return word.length() > plural.length() && word.endsWith(plural);
   }

   private String replacedIn(String word) {
      return word.substring(0, word.length() - plural.length()) + singular;
   }
}
