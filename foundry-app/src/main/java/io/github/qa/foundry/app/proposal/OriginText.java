package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.domain.shared.Language;
import java.util.Arrays;

/**
 * The origin of a value (E1.8) as the review shows it, in the request's
 * language (E1.21): the core writes it {@code contract},
 * {@code dictionary <file>}, {@code gherkin <scenario>},
 * {@code technique <algorithm>}, {@code dispatch key} or the versioned
 * generator ({@code generators.format v1}); each kind has its message
 * {@code origin.<kind>}, the rest of the text as its parameter.
 */
enum OriginText {
   CONTRACT("contract", "origin.contract"), DISPATCH("dispatch key", "origin.dispatch"), DICTIONARY("dictionary ",
         "origin.dictionary"), GHERKIN("gherkin ", "origin.gherkin"), TECHNIQUE("technique ", "origin.technique");

   private final String prefix;
   private final String key;

   OriginText(String prefix, String key) {
      this.prefix = prefix;
      this.key = key;
   }

   /** The origin in that language; a generator's when no other kind writes it. */
   static String of(String origin, Language language) {
      return Arrays.stream(values()).filter(kind -> origin.startsWith(kind.prefix)).findFirst()
            .map(kind -> Messages.text(language, kind.key, origin.substring(kind.prefix.length())))
            .orElseGet(() -> Messages.text(language, "origin.generator", origin));
   }
}
