package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;

/**
 * Handles {@link RetrieveGenerationSettings} from the team space's own folder.
 */
public final class RetrieveGenerationSettingsHandler {
   private final TeamFolder teamFolder;

   public RetrieveGenerationSettingsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public GenerationSettings handle(RetrieveGenerationSettings query) {
      return new GenerationSettings(null, null, null);
   }
}
