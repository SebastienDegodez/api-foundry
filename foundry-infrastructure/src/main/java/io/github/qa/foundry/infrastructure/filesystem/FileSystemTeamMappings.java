package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.cfg.JsonNodeFeature;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import io.github.qa.foundry.domain.teamcontext.TrafficMapping;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.logging.Logger;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;

/**
 * Reads the sections {@code gherkin} and {@code traffic} of each team space's
 * {@code <directory>/<team space>/.foundry/mappings.yaml} (PRD §10, §14):
 * {@code scenarios} (each a {@code ref} and an {@code operation}) and
 * {@code steps} (each a {@code pattern} and an {@code operation}); the flows
 * bound to an API (each a {@code service}, an {@code api} and a
 * {@code version}). Anti-Corruption Layer: no YAML or file-system type leaves
 * it. No file, no section or no list reads as no mapping; an entry without
 * source or operation links nothing, so its scenarios are reported uncovered.
 */
public final class FileSystemTeamMappings implements TeamMappings, TeamTrafficMappings {
   private static final String MAPPINGS_FILE = ".foundry/mappings.yaml";
   private static final String OPERATION = "operation";
   private static final long LARGEST = 1_048_576;
   private static final Logger LOG = Logger.getLogger(FileSystemTeamMappings.class.getName());

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory());
   /**
    * Reads a number as written: an unquoted {@code version: 1.10} stays
    * {@code 1.10}, never {@code 1.1}.
    */
   private final ObjectMapper exactYaml = new ObjectMapper(new YAMLFactory())
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .configure(JsonNodeFeature.STRIP_TRAILING_BIGDECIMAL_ZEROES, false);
   private final Path directory;

   public FileSystemTeamMappings(Path directory) {
      this.directory = directory;
   }

   /**
    * Its section {@code gherkin}. As for {@code traffic}, a file larger than
    * {@value #LARGEST} bytes, one whose real path leaves the team space's folder
    * (§11 Isolation), or one that cannot be read reads as no mapping, logged; an
    * entry whose source or operation is not a text is skipped alone. Never fails
    * the list it serves.
    */
   @Override
   public GherkinMappings gherkin(TeamSpaceId teamSpaceId) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(MAPPINGS_FILE);
      try {
         if (!ownFile(teamSpaceId, file)) {
            return GherkinMappings.none();
         }
         JsonNode gherkin = read(yaml, file).path("gherkin");
         return new GherkinMappings(mappings(gherkin.path("scenarios"), "ref"),
               mappings(gherkin.path("steps"), "pattern"));
      } catch (RuntimeException unreadable) {
         LOG.warning(() -> "The Gherkin mappings of " + teamSpaceId.value() + " cannot be read: "
               + unreadable.getClass().getSimpleName());
         return GherkinMappings.none();
      }
   }

   /**
    * Its section {@code traffic} (E2.4): each entry a {@code service}, an
    * {@code api} and its {@code version}. A file larger than {@value #LARGEST}
    * bytes, one whose real path leaves the team space's folder (§11 Isolation), or
    * one that cannot be read reads as no mapping, logged; an entry without
    * service, API or version, or one naming no valid API, is skipped alone; a
    * version is read as written ({@code 1.10}). Never fails the list it serves.
    */
   @Override
   public TrafficMappings traffic(TeamSpaceId teamSpaceId) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(MAPPINGS_FILE);
      try {
         if (!ownFile(teamSpaceId, file)) {
            return TrafficMappings.none();
         }
         return new TrafficMappings(StreamSupport.stream(read(exactYaml, file).path("traffic").spliterator(), false)
               .filter(FileSystemTeamMappings::complete).flatMap(entry -> mapping(teamSpaceId, entry).stream())
               .toList());
      } catch (RuntimeException unreadable) {
         LOG.warning(() -> "The traffic mappings of " + teamSpaceId.value() + " cannot be read: "
               + unreadable.getClass().getSimpleName());
         return TrafficMappings.none();
      }
   }

   /**
    * One entry; none, logged, when it names no valid API: the other entries of the
    * file still bind.
    */
   private static Optional<TrafficMapping> mapping(TeamSpaceId teamSpaceId, JsonNode entry) {
      try {
         return Optional.of(
               new TrafficMapping(text(entry, "service"), ApiIdentity.of(text(entry, "api"), text(entry, "version"))));
      } catch (RuntimeException invalid) {
         LOG.warning(() -> "A traffic mapping of " + teamSpaceId.value() + " is skipped: "
               + invalid.getClass().getSimpleName());
         return Optional.empty();
      }
   }

   private static boolean complete(JsonNode entry) {
      return Stream.of("service", "api", "version").allMatch(field -> !text(entry, field).isEmpty());
   }

   private static String text(JsonNode entry, String field) {
      return entry.path(field).isValueNode() ? entry.path(field).asText().strip() : "";
   }

   /**
    * Whether this file is a regular file of at most {@value #LARGEST} bytes whose
    * real path stays in the team space's folder.
    */
   private boolean ownFile(TeamSpaceId teamSpaceId, Path file) {
      if (!Files.isRegularFile(file)) {
         return false;
      }
      try {
         boolean own = file.toRealPath().startsWith(directory.resolve(teamSpaceId.value()).toRealPath());
         if (!own || Files.size(file) > LARGEST) {
            throw new IllegalStateException("not a mappings file of the team space");
         }
         return true;
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static List<GherkinMapping> mappings(JsonNode entries, String source) {
      return StreamSupport.stream(entries.spliterator(), false)
            .filter(entry -> !text(entry, source).isEmpty() && !text(entry, OPERATION).isEmpty())
            .map(entry -> new GherkinMapping(text(entry, source), new OperationKey(text(entry, OPERATION)))).toList();
   }

   private static JsonNode read(ObjectMapper mapper, Path file) {
      try {
         return mapper.readTree(file.toFile());
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
