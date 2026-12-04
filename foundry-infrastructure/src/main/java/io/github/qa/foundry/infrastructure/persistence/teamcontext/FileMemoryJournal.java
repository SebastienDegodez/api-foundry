package io.github.qa.foundry.infrastructure.persistence.teamcontext;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.MemoryMark;
import io.github.qa.foundry.domain.teamcontext.MemoryVerdict;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Clock;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The memory journal of each team space (E4.2, PRD H1), beside the decision
 * journal: one JSON object per line ({@code field}, {@code value},
 * {@code verdict}, {@code proposal}, {@code author}, {@code at}), appended
 * under an exclusive file lock and read under a shared one, so that every
 * replica shares it (§11 Audit). The confirmations go to
 * {@code <directory>/<team space>/memory.jsonl}, of which only the last
 * {@value #TAIL} bytes are read, whatever its size; the discards go to
 * {@code memory-discards.jsonl}, read whole and never cut, so that a value
 * discarded for good is never proposed again (one line per person's click on a
 * proposed value, field and value bounded). A line it cannot read, or whose
 * field or value is out of bounds, is skipped with a warning. A team space
 * reads only its own files (§11 Isolation).
 */
public final class FileMemoryJournal implements MemoryJournal {
   static final int TAIL = 16 * 1024 * 1024;
   private static final System.Logger LOG = System.getLogger(FileMemoryJournal.class.getName());
   private static final String CONFIRMATIONS = "memory.jsonl";
   private static final String DISCARDS = "memory-discards.jsonl";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;
   private final Clock clock;

   public FileMemoryJournal(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author) {
      Path file = file(teamSpaceId, entry.verdict() == MemoryVerdict.DISCARDED ? DISCARDS : CONFIRMATIONS);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(entry, author, clock)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
               StandardOpenOption.APPEND); FileLock lock = channel.lock()) {
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the memory journal " + file, e);
      }
   }

   @Override
   public synchronized TeamMemory memory(TeamSpaceId teamSpaceId) {
      return new TeamMemory(Stream.concat(entries(file(teamSpaceId, DISCARDS), Long.MAX_VALUE).stream(),
            entries(file(teamSpaceId, CONFIRMATIONS), TAIL).stream()).toList());
   }

   /** The entries of the last {@code tail} bytes of this file. */
   private static List<MemoryEntry> entries(Path file, long tail) {
      if (!Files.exists(file)) {
         return List.of();
      }
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         long start = Math.max(0, channel.size() - tail);
         ByteBuffer content = ByteBuffer.allocate(Math.toIntExact(channel.size() - start));
         channel.position(start);
         while (content.hasRemaining() && channel.read(content) >= 0) {
            // reads the tail of the file under the shared lock
         }
         List<String> lines = new String(content.array(), 0, content.position(), StandardCharsets.UTF_8).lines()
               .toList();
         return lines.stream().skip(start > 0 ? 1 : 0).filter(line -> !line.isBlank())
               .flatMap(line -> entry(file, line).stream()).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the memory journal " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId, String name) {
      return directory.resolve(teamSpaceId.value()).resolve(name);
   }

   private static Optional<MemoryEntry> entry(Path file, String line) {
      try {
         return JSON.readValue(line, Line.class).entry();
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the memory journal {0}", file);
         return Optional.empty();
      }
   }

   /** One entry as a line of the journal file. Additions only. */
   record Line(String field, String value, String verdict, String proposal, String author, String at) {
      static Line of(MemoryEntry entry, String author, Clock clock) {
         return new Line(entry.value().field().name(), entry.value().value().text(), entry.verdict().name(),
               entry.proposal(), author, clock.instant().toString());
      }

      Optional<MemoryEntry> entry() {
         MemoryMark mark = new MemoryMark(MemoryVerdict.valueOf(verdict), proposal);
         return LearnedValue.named(field, value).map(learned -> new MemoryEntry(learned, mark));
      }
   }
}
