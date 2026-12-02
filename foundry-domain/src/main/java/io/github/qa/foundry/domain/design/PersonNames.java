package io.github.qa.foundry.domain.design;

import java.text.Normalizer;
import java.util.List;
import java.util.Locale;

/**
 * Fictitious first and last names of a language, and the email address made of
 * them on the domain reserved for examples.
 */
record PersonNames(List<String> first, List<String> last) {
   PersonNames {
      first = List.copyOf(first);
      last = List.copyOf(last);
   }

   String firstName(Draws draws) {
      return draws.oneOf(first);
   }

   String lastName(Draws draws) {
      return draws.oneOf(last);
   }

   /** {@code lea.durand@example.com}. */
   String email(Draws draws) {
      return ascii(firstName(draws)) + "." + ascii(lastName(draws)) + "@example.com";
   }

   private static String ascii(String name) {
      return Normalizer.normalize(name, Normalizer.Form.NFD).replaceAll("\\p{M}", "").toLowerCase(Locale.ROOT);
   }
}
