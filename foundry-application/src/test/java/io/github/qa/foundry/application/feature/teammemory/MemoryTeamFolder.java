package io.github.qa.foundry.application.feature.teammemory;

import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.Seed;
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
 * In-memory team folders of the team memory scenarios: a seed, and the texts of
 * the files of {@code .foundry/memory/}, read as a YAML key followed by its
 * list items. The YAML reader of the files on disk is proven by the
 * foundry-infrastructure and foundry-app tests.
 */
public final class MemoryTeamFolder implements TeamFolder, TeamFolderFiles {
   private final Map<TeamSpaceId, Map<String, String>> memory = new HashMap<>();

   /** A memory file of the team space holding this field and these values. */
   public void store(TeamSpaceId teamSpaceId, String file, String field, List<String> values) {
      StringBuilder text = new StringBuilder(field).append(":\n");
      values.forEach(value -> text.append("  - ").append(value).append('\n'));
      memory.computeIfAbsent(teamSpaceId, space -> new TreeMap<>()).put(file, text.toString());
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      return new TeamConfiguration(Optional.of(new Seed("4211")), new PrLanguage("fr"));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   @Override
   public List<TeamDictionary> readMemory(TeamSpaceId teamSpaceId) {
      return memory.getOrDefault(teamSpaceId, Map.of()).entrySet().stream()
            .map(file -> readDictionary(new DictionaryName(file.getKey()), file.getValue())).toList();
   }

   @Override
   public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
      return Optional.empty();
   }

   @Override
   public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
      return Optional.empty();
   }

   @Override
   public Optional<String> memoryText(TeamSpaceId teamSpaceId, DictionaryName file) {
      return Optional.ofNullable(memory.getOrDefault(teamSpaceId, Map.of()).get(file.value()));
   }

   @Override
   public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
      List<String> lines = text.lines().filter(line -> !line.isBlank()).toList();
      if (lines.isEmpty() || !lines.getFirst().endsWith(":")
            || !lines.subList(1, lines.size()).stream().allMatch(line -> line.strip().startsWith("- "))) {
         throw new DictionaryNotReadable(dictionary);
      }
      String field = lines.getFirst().substring(0, lines.getFirst().length() - 1);
      return new TeamDictionary(dictionary, field,
            lines.subList(1, lines.size()).stream().map(line -> line.strip().substring(2).strip()).toList());
   }
}
