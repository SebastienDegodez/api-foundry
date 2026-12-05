package io.github.qa.foundry.application.feature.algorithmcatalogue;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The {@code config.yaml} of each team space as text (internal gateway,
 * in-memory by policy); a team folder holds no dictionary here.
 */
final class ConfigurationTexts implements TeamFolderFiles {
   private final Map<TeamSpaceId, String> configurations = new HashMap<>();

   void write(TeamSpaceId teamSpaceId, String text) {
      configurations.put(teamSpaceId, text);
   }

   void makeUnreadable(TeamSpaceId teamSpaceId) {
      configurations.put(teamSpaceId, null);
   }

   @Override
   public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
      return Optional.empty();
   }

   @Override
   public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
      if (configurations.containsKey(teamSpaceId) && configurations.get(teamSpaceId) == null) {
         throw new UncheckedIOException(new IOException("config.yaml is not UTF-8 text"));
      }
      return Optional.ofNullable(configurations.get(teamSpaceId));
   }

   @Override
   public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
      throw new UnsupportedOperationException("no dictionary in this team folder");
   }
}
