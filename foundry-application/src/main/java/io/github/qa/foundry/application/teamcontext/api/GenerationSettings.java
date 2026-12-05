package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.DisabledAlgorithms;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.List;

/**
 * Published read model: the seed a generation draws from, its examples mode and
 * the language of the team space ({@code fr}, {@code en}), its dictionaries
 * (E1.1), the files of its promoted memory, rank 4 (E4.2) and the algorithms it
 * switched off (E1.12).
 */
public record GenerationSettings(Seed seed, ExamplesMode examples, String language, List<DictionaryValues> dictionaries,
      List<DictionaryValues> memory, DisabledAlgorithms disabled) {
   public GenerationSettings {
      dictionaries = List.copyOf(dictionaries);
      memory = List.copyOf(memory);
   }

   /** The settings of a team space that switched no algorithm off. */
   public GenerationSettings(Seed seed, ExamplesMode examples, String language, List<DictionaryValues> dictionaries,
         List<DictionaryValues> memory) {
      this(seed, examples, language, dictionaries, memory, DisabledAlgorithms.none());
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
