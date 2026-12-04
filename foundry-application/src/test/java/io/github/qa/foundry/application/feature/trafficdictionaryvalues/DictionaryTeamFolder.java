package io.github.qa.foundry.application.feature.trafficdictionaryvalues;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.TreeMap;

/**
 * In-memory team folders of the traffic dictionary values scenarios (internal
 * gateway, in-memory by policy): each team space's CSV dictionaries as texts,
 * read as one column whose first line is the field. The CSV and YAML readers of
 * the files on disk are proven by the foundry-infrastructure and foundry-app
 * tests.
 */
final class DictionaryTeamFolder implements TeamFolder, TeamFolderFiles {
   private final Map<TeamSpaceId, Map<String, String>> dictionaries = new HashMap<>();

   /** A CSV dictionary of the team space: its field, then one value a line. */
   void dictionary(TeamSpaceId teamSpaceId, String name, String field, List<String> values) {
      StringBuilder text = new StringBuilder(field).append('\n');
      values.forEach(value -> text.append(value).append('\n'));
      dictionaries.computeIfAbsent(teamSpaceId, space -> new TreeMap<>()).put(name, text.toString());
   }

   /** A dictionary of the team space as this exact text. */
   void dictionaryText(TeamSpaceId teamSpaceId, String name, String text) {
      dictionaries.computeIfAbsent(teamSpaceId, space -> new TreeMap<>()).put(name, text);
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      return new TeamConfiguration(Optional.empty(), new PrLanguage("fr"));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return texts(teamSpaceId).keySet().stream().map(DictionaryName::new).toList();
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return texts(teamSpaceId).entrySet().stream()
            .map(entry -> readDictionary(new DictionaryName(entry.getKey()), entry.getValue())).toList();
   }

   @Override
   public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
      return Optional.ofNullable(texts(teamSpaceId).get(dictionary.value()));
   }

   @Override
   public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
      return Optional.empty();
   }

   @Override
   public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
      List<String> lines = text.lines().map(String::trim).filter(line -> !line.isEmpty()).toList();
      if (lines.isEmpty()) {
         throw new DictionaryNotReadable(dictionary);
      }
      return new TeamDictionary(dictionary, lines.getFirst(), lines.subList(1, lines.size()));
   }

   private Map<String, String> texts(TeamSpaceId teamSpaceId) {
      return dictionaries.getOrDefault(teamSpaceId, Map.of());
   }
}
