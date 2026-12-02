package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Optional;

/**
 * A language Foundry speaks, French or English (E1.21, §11 Langues). A person
 * reads Foundry in their own language; a team space writes its pull requests in
 * its own. Never an input of generation: artefacts are never translated. Shared
 * kernel.
 */
public enum Language {
   FRENCH("fr"), ENGLISH("en");

   private final String tag;

   Language(String tag) {
      this.tag = tag;
   }

   /** The language tag of the message file: {@code fr}, {@code en}. */
   public String tag() {
      return tag;
   }

   /**
    * The first supported language among a person's preferred ones, in their order
    * of preference; English when none is supported.
    */
   public static Language preferredAmong(List<String> languageTags) {
      return languageTags.stream().map(Language::supporting).flatMap(Optional::stream).findFirst().orElse(ENGLISH);
   }

   private static Optional<Language> supporting(String languageTag) {
      String primary = languageTag.strip().split("-", 2)[0].toLowerCase(Locale.ROOT);
      return Arrays.stream(values()).filter(language -> language.tag.equals(primary)).findFirst();
   }
}
