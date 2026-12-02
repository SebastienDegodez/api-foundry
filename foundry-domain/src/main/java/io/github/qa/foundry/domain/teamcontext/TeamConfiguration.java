package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * What a team's {@code .foundry/config.yaml} sets: its generation preferences,
 * its seed, when it has one, and its examples mode, and the language of its
 * pull requests (E1.7, E1.16, PRD §10).
 */
public record TeamConfiguration(GenerationPreferences generation, PrLanguage pullRequestLanguage) {
   public TeamConfiguration(Optional<Seed> seed, PrLanguage pullRequestLanguage, ExamplesMode examples) {
      this(new GenerationPreferences(seed, examples), pullRequestLanguage);
   }

   /** A configuration that names no examples mode: complete examples. */
   public TeamConfiguration(Optional<Seed> seed, PrLanguage pullRequestLanguage) {
      this(seed, pullRequestLanguage, ExamplesMode.COMPLETE);
   }

   /** Its seed, when it has one (E1.7). */
   public Optional<Seed> seed() {
      return generation.seed();
   }

   /** Its examples mode (E1.16). */
   public ExamplesMode examples() {
      return generation.examples();
   }

   /**
    * The seed a generation draws from; refused with {@link SeedMissing} when the
    * configuration has none (E1.7).
    */
   public Seed generationSeed() {
      return generation.generationSeed();
   }
}
