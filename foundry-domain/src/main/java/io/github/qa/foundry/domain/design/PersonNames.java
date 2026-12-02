package io.github.qa.foundry.domain.design;

import java.text.Normalizer;
import java.util.List;
import java.util.Locale;
import java.util.Random;

/**
 * Fictitious first and last names of a language, and the email address made of
 * them on the domain reserved for examples.
 */
record PersonNames(List<String> first, List<String> last) {
   PersonNames {
      first = List.copyOf(first);
      last = List.copyOf(last);
   }

   String firstName(Random random) {
      return first.get(random.nextInt(first.size()));
   }

   String lastName(Random random) {
      return last.get(random.nextInt(last.size()));
   }

   /** {@code lea.durand@example.com}. */
   String email(Random random) {
      return ascii(firstName(random)) + "." + ascii(lastName(random)) + "@example.com";
   }

   private static String ascii(String name) {
      return Normalizer.normalize(name, Normalizer.Form.NFD).replaceAll("\\p{M}", "").toLowerCase(Locale.ROOT);
   }
}
