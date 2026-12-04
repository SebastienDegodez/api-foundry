package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.stream.StreamSupport;

/**
 * Reads the section {@code gherkin} of each team space's
 * {@code <directory>/<team space>/.foundry/mappings.yaml} (PRD §10, §14):
 * {@code scenarios} (each a {@code ref} and an {@code operation}) and
 * {@code steps} (each a {@code pattern} and an {@code operation}).
 * Anti-Corruption Layer: no YAML or file-system type leaves it. No file, no
 * section or no list reads as no mapping; an entry without source or operation
 * links nothing, so its scenarios are reported uncovered.
 */
public final class FileSystemTeamMappings implements TeamMappings, TeamTrafficMappings {
   private static final String MAPPINGS_FILE = ".foundry/mappings.yaml";
   private static final String OPERATION = "operation";

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory());
   private final Path directory;

   public FileSystemTeamMappings(Path directory) {
      this.directory = directory;
   }

   @Override
   public GherkinMappings gherkin(TeamSpaceId teamSpaceId) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(MAPPINGS_FILE);
      if (!Files.isRegularFile(file)) {
         return GherkinMappings.none();
      }
      JsonNode gherkin = read(file).path("gherkin");
      return new GherkinMappings(mappings(gherkin.path("scenarios"), "ref"),
            mappings(gherkin.path("steps"), "pattern"));
   }

   @Override
   public TrafficMappings traffic(TeamSpaceId teamSpaceId) {
      return TrafficMappings.none();
   }

   private static List<GherkinMapping> mappings(JsonNode entries, String source) {
      return StreamSupport.stream(entries.spliterator(), false)
            .filter(entry -> !entry.path(source).asText().isBlank() && !entry.path(OPERATION).asText().isBlank())
            .map(entry -> new GherkinMapping(entry.path(source).asText(),
                  new OperationKey(entry.path(OPERATION).asText())))
            .toList();
   }

   private JsonNode read(Path file) {
      try {
         return yaml.readTree(file.toFile());
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
