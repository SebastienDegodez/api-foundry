package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;

/**
 * Published read model: the seed a generation draws from, its examples mode and
 * the language of the team space ({@code fr}, {@code en}) and its dictionaries
 * (E1.1).
 */
public record GenerationSettings(Seed seed, ExamplesMode examples, String language,
      List<DictionaryValues> dictionaries) {
   public GenerationSettings {
      dictionaries = List.copyOf(dictionaries);
   }

   /** The settings of a team space without dictionary. */
   public GenerationSettings(Seed seed, ExamplesMode examples, String language) {
      this(seed, examples, language, List.of());
   }
}
