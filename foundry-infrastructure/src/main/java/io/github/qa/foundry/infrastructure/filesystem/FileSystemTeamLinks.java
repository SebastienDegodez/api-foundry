package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.LinkOption;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.attribute.BasicFileAttributes;
import java.time.Duration;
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
 * one that is not a regular file (a symbolic link, a named pipe, a folder), one
 * in a folder whose real path leaves the team space's (§11 Isolation), or one
 * that cannot be read reads as no link, logged; a value that is not a text
 * reads as empty, so that its entry is skipped alone. Never fails the
 * composition it serves.
 */
public final class FileSystemTeamLinks implements TeamLinkFiles {
   private static final String LINKS_FILE = ".foundry/dictionaries/links.yaml";
   private static final long LARGEST = 1_048_576;
   private static final Duration LONGEST_WAIT = Duration.ofSeconds(2);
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
         if (!Files.exists(file, LinkOption.NOFOLLOW_LINKS)) {
            return List.of();
         }
         return StreamSupport.stream(yaml.readTree(read(teamSpaceId, file)).path("links").spliterator(), false)
               .map(FileSystemTeamLinks::link).toList();
      } catch (IOException | RuntimeException unreadable) {
         LOG.warning(() -> "The links of " + teamSpaceId.value() + " cannot be read: "
               + unreadable.getClass().getSimpleName());
         return List.of();
      }
   }

   /**
    * The bytes of the file: a regular file, not a symbolic link nor a named pipe,
    * in a folder whose real path stays in the team space's, opened once without
    * following a link; at most {@value #LARGEST} bytes, read within two seconds
    * ({@link PatientReading}), its reader never left blocked.
    */
   private byte[] read(TeamSpaceId teamSpaceId, Path file) throws IOException {
      BasicFileAttributes attributes = Files.readAttributes(file, BasicFileAttributes.class, LinkOption.NOFOLLOW_LINKS);
      if (!attributes.isRegularFile() || attributes.size() > LARGEST) {
         throw new IllegalStateException("not a links file within bounds");
      }
      if (!file.getParent().toRealPath().startsWith(directory.resolve(teamSpaceId.value()).toRealPath())) {
         throw new IllegalStateException("not a links file of the team space");
      }
      return PatientReading.bytes(file, LARGEST, LONGEST_WAIT);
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
}
