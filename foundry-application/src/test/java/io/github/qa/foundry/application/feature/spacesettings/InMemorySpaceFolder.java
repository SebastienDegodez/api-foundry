package io.github.qa.foundry.application.feature.spacesettings;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory team folders of the acceptance tests (internal gateway, in-memory
 * by policy): each team space's {@code config.yaml} as a text, no dictionary.
 * The file read on disk is proven by the foundry-infrastructure and foundry-app
 * tests.
 */
final class InMemorySpaceFolder implements TeamFolderFiles {
   private final Map<TeamSpaceId, String> configurations = new HashMap<>();

   void configuration(TeamSpaceId teamSpaceId, String text) {
      configurations.put(teamSpaceId, text);
   }

   @Override
   public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
      return Optional.empty();
   }

   @Override
   public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(configurations.get(teamSpaceId));
   }

   @Override
   public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
      throw new DictionaryNotReadable(dictionary);
   }
}
