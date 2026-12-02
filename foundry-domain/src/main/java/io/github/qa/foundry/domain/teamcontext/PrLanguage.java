package io.github.qa.foundry.domain.teamcontext;

import java.util.Set;

/**
 * The language of a team's pull requests: {@code fr} or {@code en} (PRD §11
 * Languages); {@code en} when the configuration names none.
 */
public record PrLanguage(String code) {
   private static final Set<String> SUPPORTED = Set.of("fr", "en");
   private static final PrLanguage DEFAULT = new PrLanguage("en");

   public PrLanguage {
      if (!SUPPORTED.contains(code)) {
         throw new PrLanguageNotSupported(code);
      }
   }

   /** The language a configuration names, or the default when it names none. */
   public static PrLanguage configured(String code) {
      if (code == null) {
         return DEFAULT;
      }
      return new PrLanguage(code);
   }
}
