package io.github.qa.foundry.domain.shared;

import java.util.List;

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
      return null;
   }
}
