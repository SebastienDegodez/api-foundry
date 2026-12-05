package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link RetrieveGenerationSettings} from the team space's own folder:
 * its seed, refused with SeedMissing when it has none, its examples mode and
 * its language, the PR language until the space has one of its own, its
 * dictionaries, its promoted memory files and the algorithms it switched off,
 * read again on every call (E1.1, E4.2, E1.12).
 */
public final class RetrieveGenerationSettingsHandler {
   private final TeamFolder teamFolder;

   public RetrieveGenerationSettingsHandler(TeamFolder teamFolder) {
      this.teamFolder = teamFolder;
   }

   public GenerationSettings handle(RetrieveGenerationSettings query) {
      return settings(query, teamFolder.configuration(query.teamSpaceId()).generationSeed());
   }

   /**
    * The same settings when the team space has a seed, none otherwise: for a use
    * case that goes on without drawing, such as keeping a masked value to complete
    * (E2.15).
    */
   public Optional<GenerationSettings> handleIfSeeded(RetrieveGenerationSettings query) {
      return teamFolder.configuration(query.teamSpaceId()).seed().map(seed -> settings(query, seed));
   }

   private GenerationSettings settings(RetrieveGenerationSettings query, Seed seed) {
      TeamConfiguration configuration = teamFolder.configuration(query.teamSpaceId());
      return new GenerationSettings(seed, configuration.examples(), configuration.pullRequestLanguage().code(),
            values(teamFolder.readDictionaries(query.teamSpaceId())),
            values(teamFolder.readMemory(query.teamSpaceId())), teamFolder.disabledAlgorithms(query.teamSpaceId()));
   }

   private static List<DictionaryValues> values(List<TeamDictionary> files) {
      return files.stream()
            .map(dictionary -> new DictionaryValues(dictionary.name().value(), dictionary.field(), dictionary.values()))
            .toList();
   }
}
