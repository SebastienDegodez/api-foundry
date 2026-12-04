package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;

/**
 * Published read model: the seed a generation draws from, its examples mode and
 * the language of the team space ({@code fr}, {@code en}), its dictionaries
 * (E1.1) and the files of its promoted memory, rank 4 (E4.2).
 */
public record GenerationSettings(Seed seed, ExamplesMode examples, String language, List<DictionaryValues> dictionaries,
      List<DictionaryValues> memory) {
   public GenerationSettings {
      dictionaries = List.copyOf(dictionaries);
      memory = List.copyOf(memory);
   }

   /** The settings of a team space without promoted memory. */
   public GenerationSettings(Seed seed, ExamplesMode examples, String language, List<DictionaryValues> dictionaries) {
      this(seed, examples, language, dictionaries, List.of());
   }

   /** The settings of a team space without dictionary. */
   public GenerationSettings(Seed seed, ExamplesMode examples, String language) {
      this(seed, examples, language, List.of());
   }
}
