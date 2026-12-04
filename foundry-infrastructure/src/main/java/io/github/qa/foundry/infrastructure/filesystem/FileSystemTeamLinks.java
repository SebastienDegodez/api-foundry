package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;
import java.util.logging.Logger;
import java.util.stream.StreamSupport;

/**
 * Reads the links each team space declares in
 * {@code <directory>/<team space>/.foundry/dictionaries/links.yaml} (E3.4): a
 * list {@code links}, each entry an {@code operation}, a {@code target} and a
 * map {@code parameters} of runtime expressions. Anti-Corruption Layer: no YAML
 * or file-system type leaves it. A file larger than {@value #LARGEST} bytes,
 * one whose real path leaves the team space's folder (§11 Isolation), or one
 * that cannot be read reads as no link, logged; a value that is not a text
 * reads as empty, so that its entry is skipped alone. Never fails the
 * composition it serves.
 */
public final class FileSystemTeamLinks implements TeamLinkFiles {
   private static final String LINKS_FILE = ".foundry/dictionaries/links.yaml";
   private static final long LARGEST = 1_048_576;
   private static final Logger LOG = Logger.getLogger(FileSystemTeamLinks.class.getName());

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory());
   private final Path directory;

   public FileSystemTeamLinks(Path directory) {
      this.directory = directory;
   }

   @Override
   public List<DeclaredLink> links(TeamSpaceId teamSpaceId) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(LINKS_FILE);
      try {
         if (!ownFile(teamSpaceId, file)) {
            return List.of();
         }
         return StreamSupport.stream(yaml.readTree(file.toFile()).path("links").spliterator(), false)
               .map(FileSystemTeamLinks::link).toList();
      } catch (IOException | RuntimeException unreadable) {
         LOG.warning(() -> "The links of " + teamSpaceId.value() + " cannot be read: "
               + unreadable.getClass().getSimpleName());
         return List.of();
      }
   }

   private static DeclaredLink link(JsonNode entry) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      entry.path("parameters").properties()
            .forEach(parameter -> parameters.put(parameter.getKey(), text(parameter.getValue())));
      return new DeclaredLink(text(entry.path("operation")), text(entry.path("target")), parameters);
   }

   private static String text(JsonNode value) {
      return value.isValueNode() ? value.asText() : "";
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
            throw new IllegalStateException("not a links file of the team space");
         }
         return true;
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
