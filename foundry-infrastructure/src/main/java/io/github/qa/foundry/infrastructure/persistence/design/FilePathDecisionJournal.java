package io.github.qa.foundry.infrastructure.persistence.design;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PathCorrection;
import io.github.qa.foundry.domain.design.PathDecision;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.Channels;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.List;
import java.util.Optional;

/**
 * The path decisions of each team space, kept on disk so that they survive a
 * restart and apply to every later call (E2.12, PRD §11 Audit): one JSON object
 * per line in {@code <directory>/<team space>/path-decisions.jsonl}, appended,
 * never rewritten. Several replicas may share the directory: each append holds
 * an exclusive file lock and each read a shared one, streaming the lines (a
 * byte that is not UTF-8, such as a character torn by a crash, is replaced). A
 * file that does not end a line (a crash tore the last append) gets one before
 * the next append. A line it cannot read (torn, or a decision a later version
 * wrote) is skipped with a warning; unknown fields are ignored. A team space
 * reads only its own file (§11 Isolation). Patterns are kept as text: read
 * back, their names are a person's.
 */
public final class FilePathDecisionJournal implements PathDecisionJournal {
   private static final System.Logger LOG = System.getLogger(FilePathDecisionJournal.class.getName());
   private static final String FILE = "path-decisions.jsonl";
   private static final String CONFIRMED = "CONFIRMED";
   private static final String CORRECTED = "CORRECTED";
   private static final byte[] NEW_LINE = {'\n'};
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FilePathDecisionJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, PathPatternDecided decided) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(decided)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.READ,
               StandardOpenOption.WRITE); FileLock lock = channel.lock()) {
            channel.position(channel.size());
            if (!endsWithNewLine(channel)) {
               channel.write(ByteBuffer.wrap(NEW_LINE));
            }
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the path decisions journal " + file, e);
      }
   }

   @Override
   public synchronized List<PathPatternDecided> decisions(TeamSpaceId teamSpaceId) {
      Path file = file(teamSpaceId);
      if (!Files.exists(file)) {
         return List.of();
      }
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         BufferedReader reader = new BufferedReader(Channels.newReader(channel, StandardCharsets.UTF_8.newDecoder()
               .onMalformedInput(CodingErrorAction.REPLACE).onUnmappableCharacter(CodingErrorAction.REPLACE), -1));
         return reader.lines().filter(line -> !line.isBlank()).flatMap(line -> decided(file, line).stream()).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the path decisions journal " + file, e);
      } catch (UncheckedIOException e) {
         throw new UncheckedIOException("Cannot read the path decisions journal " + file, e.getCause());
      }
   }

   /**
    * Whether the file is empty or ends a line: a line torn by a crash is closed
    * before the next one, so that one stays readable.
    */
   private static boolean endsWithNewLine(FileChannel channel) throws IOException {
      if (channel.size() == 0) {
         return true;
      }
      ByteBuffer last = ByteBuffer.allocate(1);
      channel.read(last, channel.size() - 1);
      return last.get(0) == NEW_LINE[0];
   }

   private Path file(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FILE);
   }

   private static Optional<PathPatternDecided> decided(Path file, String line) {
      try {
         return Optional.of(JSON.readValue(line, Line.class).decided());
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the path decisions journal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   /** One decision as a line of the journal file. Additions only. */
   record Line(String decision, String pattern, String corrected, String decider, String decidedAt) {
      static Line of(PathPatternDecided decided) {
         PathDecisionStamp stamp = decided.stamp();
         return switch (decided.decision()) {
            case PathConfirmation confirmation -> new Line(CONFIRMED, confirmation.pattern().text(), null,
                  stamp.decider().name(), stamp.decidedAt().toString());
            case PathCorrection correction -> new Line(CORRECTED, correction.proposed().text(),
                  correction.corrected().text(), stamp.decider().name(), stamp.decidedAt().toString());
         };
      }

      PathPatternDecided decided() {
         return new PathPatternDecided(pathDecision(),
               new PathDecisionStamp(new Decider(decider), Instant.parse(decidedAt)));
      }

      private PathDecision pathDecision() {
         return switch (decision) {
            case CONFIRMED -> new PathConfirmation(pattern(pattern));
            case CORRECTED -> new PathCorrection(pattern(pattern), pattern(corrected));
            default -> throw new IllegalArgumentException("Unknown path decision " + decision);
         };
      }

      private static PathPattern pattern(String text) {
         return PathPattern.parse(text, NamingOrigin.person());
      }
   }
}
