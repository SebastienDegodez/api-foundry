package io.github.qa.foundry.infrastructure.filesystem;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.InputStream;
import java.nio.channels.Channels;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.BasicFileAttributes;
import java.util.List;
import java.util.Set;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.FutureTask;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;
import java.util.logging.Logger;
import java.util.stream.StreamSupport;

/**
 * Reads the transitions each team space declares in
 * {@code <directory>/<team space>/.foundry/dictionaries/transitions.yaml}
 * (E3.5, §14): a list {@code transitions}, each entry a {@code field}, a
 * {@code from} and a {@code to} state. Anti-Corruption Layer: no YAML or
 * file-system type leaves it. A file larger than {@value #LARGEST} bytes, that
 * is not a regular file (a symbolic link, a folder), in a folder whose real
 * path leaves the team space's (§11 Isolation), or that cannot be read reads as
 * no transition, logged without its content; a value that is not a text reads
 * as empty, so that its entry is skipped alone. Never fails the composition or
 * the coverage it serves.
 */
public final class FileSystemTeamTransitions implements TeamTransitionFiles {
   private static final String TRANSITIONS_FILE = ".foundry/dictionaries/transitions.yaml";
   private static final long LARGEST = 1_048_576;
   private static final long LONGEST_WAIT_MILLIS = 2_000;
   private static final Logger LOG = Logger.getLogger(FileSystemTeamTransitions.class.getName());

   private final ObjectMapper yaml = new ObjectMapper(new YAMLFactory());
   private final Path directory;

   public FileSystemTeamTransitions(Path directory) {
      this.directory = directory;
   }

   @Override
   public List<DeclaredTransition> transitions(TeamSpaceId teamSpaceId) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(TRANSITIONS_FILE);
      try {
         if (!Files.exists(file, LinkOption.NOFOLLOW_LINKS)) {
            return List.of();
         }
         return StreamSupport.stream(yaml.readTree(read(teamSpaceId, file)).path("transitions").spliterator(), false)
               .map(FileSystemTeamTransitions::transition).toList();
      } catch (IOException | RuntimeException unreadable) {
         LOG.warning(() -> "The transitions of " + teamSpaceId.value() + " cannot be read: "
               + unreadable.getClass().getSimpleName());
         return List.of();
      }
   }

   /**
    * The bytes of the file: a regular file, not a symbolic link, in a folder whose
    * real path stays in the team space's, opened once without following a link; at
    * most {@value #LARGEST} bytes, read through a stream that stops one byte past.
    * The opening and reading run on a virtual thread given at most
    * {@value #LONGEST_WAIT_MILLIS} ms: a file swapped for a named pipe between the
    * check and the opening never holds the request.
    */
   private byte[] read(TeamSpaceId teamSpaceId, Path file) throws IOException {
      BasicFileAttributes attributes = Files.readAttributes(file, BasicFileAttributes.class, LinkOption.NOFOLLOW_LINKS);
      if (!attributes.isRegularFile() || attributes.size() > LARGEST) {
         throw new IllegalStateException("not a transitions file within bounds");
      }
      if (!file.getParent().toRealPath().startsWith(directory.resolve(teamSpaceId.value()).toRealPath())) {
         throw new IllegalStateException("not a transitions file of the team space");
      }
      FutureTask<byte[]> reading = new FutureTask<>(() -> bytes(file));
      Thread.ofVirtual().name("team-transitions").start(reading);
      try {
         return reading.get(LONGEST_WAIT_MILLIS, TimeUnit.MILLISECONDS);
      } catch (TimeoutException late) {
         reading.cancel(true);
         throw new IllegalStateException("transitions file not read in time");
      } catch (ExecutionException failed) {
         throw new IllegalStateException("transitions file not read", failed.getCause());
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException("transitions file not read", interrupted);
      }
   }

   private static byte[] bytes(Path file) throws IOException {
      try (InputStream input = Channels
            .newInputStream(Files.newByteChannel(file, Set.of(StandardOpenOption.READ, LinkOption.NOFOLLOW_LINKS)))) {
         byte[] bytes = input.readNBytes((int) LARGEST + 1);
         if (bytes.length > LARGEST) {
            throw new IllegalStateException("transitions file too large");
         }
         return bytes;
      }
   }

   private static DeclaredTransition transition(JsonNode entry) {
      return new DeclaredTransition(text(entry.path("field")), text(entry.path("from")), text(entry.path("to")));
   }

   private static String text(JsonNode value) {
      return value.isValueNode() ? value.asText() : "";
   }
}
