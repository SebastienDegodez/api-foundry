package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * Reads each team space's {@code .foundry/} folder under one directory:
 * {@code <directory>/<team space>/.foundry/} (PRD §10). Anti-Corruption Layer:
 * no YAML or file-system type leaves it. A missing folder or file reads as a
 * configuration without seed, in the default PR language and examples mode,
 * with no dictionary.
 */
public final class FileSystemTeamFolder implements TeamFolder {
   private static final String FOUNDRY_FOLDER = ".foundry";
   private static final String CONFIGURATION_FILE = "config.yaml";
   private static final String DICTIONARIES_FOLDER = "dictionaries";
   private static final Set<String> DICTIONARY_EXTENSIONS = Set.of("csv", "yaml", "yml");

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory());
   private final Path directory;

   public FileSystemTeamFolder(Path directory) {
      this.directory = directory;
   }

   @Override
   public TeamConfiguration configuration(TeamSpaceId teamSpaceId) {
      Path file = foundryFolder(teamSpaceId).resolve(CONFIGURATION_FILE);
      if (!Files.isRegularFile(file)) {
         return new TeamConfiguration(Optional.empty(), PrLanguage.configured(null));
      }
      JsonNode configuration = read(file);
      return new TeamConfiguration(text(configuration, "seed").map(Seed::new),
            PrLanguage.configured(text(configuration, "prLanguage").orElse(null)),
            ExamplesMode.configured(text(configuration, "examples").orElse(null)));
   }

   @Override
   public List<DictionaryName> dictionaries(TeamSpaceId teamSpaceId) {
      Path folder = foundryFolder(teamSpaceId).resolve(DICTIONARIES_FOLDER);
      if (!Files.isDirectory(folder)) {
         return List.of();
      }
      try (Stream<Path> files = Files.list(folder)) {
         return files.filter(Files::isRegularFile).map(file -> file.getFileName().toString())
               .filter(FileSystemTeamFolder::isDictionary).sorted().map(DictionaryName::new).toList();
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   @Override
   public List<TeamDictionary> readDictionaries(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   private Path foundryFolder(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FOUNDRY_FOLDER);
   }

   private JsonNode read(Path file) {
      try {
         return yaml.readTree(file.toFile());
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static Optional<String> text(JsonNode configuration, String key) {
      return Optional.ofNullable(configuration).map(node -> node.get(key)).filter(JsonNode::isValueNode)
            .map(JsonNode::asText).filter(value -> !value.isBlank());
   }

   private static boolean isDictionary(String fileName) {
      int dot = fileName.lastIndexOf('.');
      return dot > 0 && DICTIONARY_EXTENSIONS.contains(fileName.substring(dot + 1));
   }
}
