package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.Locale;

/**
 * The git forge a repository lives on (E1.1, E1.5), named as a team names it in
 * its settings ({@code github}), with the number of segments its repositories
 * are named by ({@code owner/name}). A repository always carries its forge, so
 * each gateway reaches only the repositories of its own forge. Shared kernel.
 */
public enum Forge {
   GITHUB("GitHub", 2);

   private final String displayName;
   private final int segments;

   Forge(String displayName, int segments) {
      this.displayName = displayName;
      this.segments = segments;
   }

   /**
    * The forge of this name ({@code github}); refused with
    * {@link RepositoryLocationInvalid} otherwise.
    */
   public static Forge named(String text) {
      return Arrays.stream(values()).filter(forge -> forge.identifier().equals(text)).findFirst()
            .orElseThrow(() -> new RepositoryLocationInvalid(String.valueOf(text)));
   }

   /** Its name in settings and requests: {@code github}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** Its name for a person: {@code GitHub}. */
   public String displayName() {
      return displayName;
   }

   int segments() {
      return segments;
   }
}
