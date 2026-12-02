package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * What a team's {@code .foundry/config.yaml} sets: its seed, when it has one,
 * and the language of its pull requests (E1.7, PRD §10).
 */
public record TeamConfiguration(Optional<Seed> seed, PrLanguage prLanguage) {
   /**
    * The seed a generation draws from; refused with {@link SeedMissing} when the
    * configuration has none (E1.7).
    */
   public Seed generationSeed() {
      return seed.orElseThrow(SeedMissing::new);
   }
}
