package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * What a team's {@code .foundry/config.yaml} sets: its seed, when it has one,
 * the language of its pull requests and its examples mode (E1.7, E1.16, PRD
 * §10).
 */
public record TeamConfiguration(Optional<Seed> seed, PrLanguage prLanguage, ExamplesMode examples) {
   /** A configuration that names no examples mode: complete examples. */
   public TeamConfiguration(Optional<Seed> seed, PrLanguage prLanguage) {
      this(seed, prLanguage, ExamplesMode.COMPLETE);
   }

   /**
    * The seed a generation draws from; refused with {@link SeedMissing} when the
    * configuration has none (E1.7).
    */
   public Seed generationSeed() {
      return seed.orElseThrow(SeedMissing::new);
   }
}
