package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import java.util.Optional;

/**
 * How a team's examples are generated: its seed, when it has one, and its
 * examples mode (E1.7, E1.16, PRD §10).
 */
public record GenerationPreferences(Optional<Seed> seed, ExamplesMode examples) {
   /**
    * The seed a generation draws from; refused with {@link SeedMissing} when none
    * is set (E1.7).
    */
   Seed generationSeed() {
      return seed.orElseThrow(SeedMissing::new);
   }
}
