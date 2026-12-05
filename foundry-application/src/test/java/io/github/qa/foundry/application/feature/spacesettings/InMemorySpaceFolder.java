package io.github.qa.foundry.application.feature.spacesettings;

import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * In-memory team folders of the acceptance tests (internal gateway, in-memory
 * by policy): each team space's {@code config.yaml} as a text, no dictionary.
 * The file read on disk is proven by the foundry-infrastructure and foundry-app
 * tests.
 */
final class InMemorySpaceFolder implements TeamFolderFiles {
   private static final Pattern LANGUAGE = Pattern.compile("^prLanguage: (\\S+)$", Pattern.MULTILINE);
   private static final Pattern RETENTION = Pattern.compile("^traffic:\n  retentionDays: (\\S+)$", Pattern.MULTILINE);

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

   @Override
   public ConfiguredSettings readConfiguration(String text) {
      Optional<String> retention = found(RETENTION, text);
      return new ConfiguredSettings(!text.contains("\n---"), found(LANGUAGE, text), retention,
            retention.filter(days -> days.matches("\\d+")).map(Long::valueOf));
   }

   private static Optional<String> found(Pattern pattern, String text) {
      Matcher matcher = pattern.matcher(text);
      return matcher.find() ? Optional.of(matcher.group(1)) : Optional.empty();
   }
}
