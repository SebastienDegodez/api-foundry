package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;

/**
 * Handles {@link RetrieveGenerationSeed}: the seed of the team space's
 * configuration; refuses with SeedMissing when it has none.
 */
public final class RetrieveGenerationSeedHandler {
   private final TeamFolder teamFolder;

   public RetrieveGenerationSeedHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public GenerationSeed handle(RetrieveGenerationSeed query) {
      return new GenerationSeed(teamFolder.configuration(query.teamSpaceId()).generationSeed());
   }
}
