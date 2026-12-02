package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;

/**
 * Handles {@link RetrieveGenerationSettings} from the team space's own folder:
 * its seed, refused with SeedMissing when it has none, its examples mode and
 * its language, the PR language until the space has one of its own, and its
 * dictionaries, read again on every call (E1.1).
 */
public final class RetrieveGenerationSettingsHandler {
   private final TeamFolder teamFolder;

   public RetrieveGenerationSettingsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public GenerationSettings handle(RetrieveGenerationSettings query) {
      TeamConfiguration configuration = teamFolder.configuration(query.teamSpaceId());
      return new GenerationSettings(configuration.generationSeed(), configuration.examples(),
            configuration.pullRequestLanguage().code(),
            teamFolder.readDictionaries(query.teamSpaceId()).stream()
                  .map(dictionary -> new DictionaryValues(dictionary.name().value(), dictionary.field(),
                        dictionary.values()))
                  .toList());
   }
}
