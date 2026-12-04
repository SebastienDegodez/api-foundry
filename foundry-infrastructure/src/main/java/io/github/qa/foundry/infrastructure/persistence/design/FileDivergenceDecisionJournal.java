package io.github.qa.foundry.infrastructure.persistence.design;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.DivergenceDecisionJournal;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.DivergenceChoice;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceField;
import io.github.qa.foundry.domain.design.DivergenceKey;
import io.github.qa.foundry.domain.design.DivergenceLocation;
import io.github.qa.foundry.domain.design.DivergencePlace;
import io.github.qa.foundry.domain.design.DivergencePoint;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.DivergenceStamp;
import io.github.qa.foundry.domain.design.DivergenceSubject;
import io.github.qa.foundry.domain.design.DivergenceVerdict;
import io.github.qa.foundry.domain.design.FieldPath;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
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
import java.util.Arrays;
import java.util.List;
import java.util.Objects;
import java.util.Optional;
import java.util.function.Predicate;

/**
 * The divergence decisions of each team space, kept on disk so that they
 * survive a restart (E2.10, PRD §11 Audit): one JSON object per line in
 * {@code <directory>/<team space>/divergence-decisions.jsonl}, appended, never
 * rewritten, beside the path decisions. Several replicas may share the
 * directory: each append holds an exclusive file lock, under which it reads
 * what the journal holds and appends only what that admits, and each read a
 * shared one, streaming the lines up to the limit asked (a byte that is not
 * UTF-8 is replaced). A file that does not end a line (a crash tore the last
 * append) gets one before the next append. A line it cannot read (torn, or
 * written by a later version) is skipped with a warning; unknown fields are
 * ignored. A team space reads only its own file (§11 Isolation). Names only: no
 * observed value is ever written.
 */
public final class FileDivergenceDecisionJournal implements DivergenceDecisionJournal {
   private static final System.Logger LOG = System.getLogger(FileDivergenceDecisionJournal.class.getName());
   private static final String FILE = "divergence-decisions.jsonl";
   private static final byte[] NEW_LINE = {'\n'};
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FileDivergenceDecisionJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized boolean record(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit,
         Predicate<List<DivergenceDecided>> admits) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(decided)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.READ,
               StandardOpenOption.WRITE); FileLock lock = channel.lock()) {
            if (!admits.test(read(channel, file, limit))) {
               return false;
            }
            channel.position(channel.size());
            if (!endsWithNewLine(channel)) {
               channel.write(ByteBuffer.wrap(NEW_LINE));
            }
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
            return true;
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the divergence decisions journal " + file, e);
      }
   }

   @Override
   public synchronized List<DivergenceDecided> decisions(TeamSpaceId teamSpaceId, int limit) {
      Path file = file(teamSpaceId);
      if (!Files.exists(file)) {
         return List.of();
      }
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         return read(channel, file, limit);
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the divergence decisions journal " + file, e);
      } catch (UncheckedIOException e) {
         throw new UncheckedIOException("Cannot read the divergence decisions journal " + file, e.getCause());
      }
   }

   /**
    * The decisions of the channel's file from its start, the line it cannot read
    * left out, at most the limit first; the channel stays open.
    */
   private static List<DivergenceDecided> read(FileChannel channel, Path file, int limit) {
      try {
         channel.position(0);
         BufferedReader reader = new BufferedReader(Channels.newReader(channel, StandardCharsets.UTF_8.newDecoder()
               .onMalformedInput(CodingErrorAction.REPLACE).onUnmappableCharacter(CodingErrorAction.REPLACE), -1));
         return reader.lines().filter(line -> !line.isBlank()).flatMap(line -> decided(file, line).stream())
               .limit(limit).toList();
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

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

   private static Optional<DivergenceDecided> decided(Path file, String line) {
      try {
         return Optional.of(JSON.readValue(line, Line.class).decided());
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the divergence decisions journal {0}: {1}",
               file, unreadable.getClass().getSimpleName());
         return Optional.empty();
      }
   }

   /** One decision as a line of the journal file. Additions only. */
   record Line(String api, String version, String operation, String part, String location, List<String> field,
         String rule, String choice, String decider, String decidedAt) {
      static Line of(DivergenceDecided decided) {
         DivergenceSubject subject = decided.verdict().subject();
         DivergenceKey key = subject.point().key();
         return new Line(subject.api().name().value(), subject.api().version().value(),
               subject.point().operation().value(), key.place().part(), key.place().field().location().identifier(),
               key.place().field().names().names(), key.rule().identifier(), decided.verdict().choice().identifier(),
               decided.stamp().decider().name(), decided.stamp().decidedAt().toString());
      }

      DivergenceDecided decided() {
         DivergenceLocation at = Arrays.stream(DivergenceLocation.values())
               .filter(known -> known.identifier().equals(location)).findFirst()
               .orElseThrow(() -> new IllegalArgumentException("Unknown location"));
         DivergenceRule found = Arrays.stream(DivergenceRule.values()).filter(known -> known.identifier().equals(rule))
               .findFirst().orElseThrow(() -> new IllegalArgumentException("Unknown rule"));
         DivergenceChoice chosen = DivergenceChoice.named(choice)
               .orElseThrow(() -> new IllegalArgumentException("Unknown choice"));
         return new DivergenceDecided(
               new DivergenceVerdict(new DivergenceSubject(ApiIdentity.of(api, version),
                     new DivergencePoint(new OperationKey(Objects.requireNonNull(operation)),
                           new DivergenceKey(new DivergencePlace(Objects.requireNonNull(part),
                                 new DivergenceField(at, new FieldPath(field))), found))),
                     chosen),
               new DivergenceStamp(new Decider(decider), Instant.parse(decidedAt)));
      }
   }
}
