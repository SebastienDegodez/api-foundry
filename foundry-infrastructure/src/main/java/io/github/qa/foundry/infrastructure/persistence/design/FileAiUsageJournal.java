package io.github.qa.foundry.infrastructure.persistence.design;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCallReason;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;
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
import java.nio.file.DirectoryStream;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardCopyOption;
import java.nio.file.StandardOpenOption;
import java.time.Clock;
import java.time.Instant;
import java.time.format.DateTimeParseException;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.locks.ReentrantLock;
import java.util.function.Consumer;

/**
 * The AI calls of each team space, kept on disk (§11 Audit, §11 Isolation): one
 * JSON object per line in {@code <directory>/<team space>/ai-calls.jsonl},
 * stamped with the time it is kept, appended under an exclusive file lock
 * (several replicas share the directory). Bounded: an append that finds the
 * file beyond {@value #LARGEST_FILE} bytes first makes it
 * {@code ai-calls.previous.jsonl}, dropping the one before, so a team space
 * keeps at most twice that; a call's input is cut at {@value #LONGEST_INPUT}
 * characters, its model at {@value #LONGEST_NAME} and its skill at
 * {@value #LONGEST_SKILL}; each line names why the call was made (E1.7), a line
 * written before that counting as a call about unwritten gaps. Read under a
 * shared lock, a line at a time and handed over at once, so that reading holds
 * no more than one call: a previous file last written before the time asked is
 * not opened, and a line kept before it is not parsed; a line it cannot read is
 * skipped with a warning. Within this process, each team space's journal is
 * written or read by one thread at a time, other team spaces never waiting. A
 * call that cannot be appended, or a journal that cannot be read, is logged and
 * answered false, never an error. A team space reads only its own files; the
 * team spaces with a journal are the folders of the directory named as a team
 * space, at most {@value #SPACES}.
 */
public final class FileAiUsageJournal implements AiUsageJournal {
   static final String FILE = "ai-calls.jsonl";
   static final String PREVIOUS = "ai-calls.previous.jsonl";
   static final long LARGEST_FILE = 4L * 1024 * 1024;
   static final int LONGEST_INPUT = 2000;
   static final int LONGEST_NAME = 64;
   /** The skills sent with a call, {@code <name>@<commit>} each (E4.1). */
   static final int LONGEST_SKILL = 512;
   static final int SPACES = 1000;
   private static final System.Logger LOG = System.getLogger(FileAiUsageJournal.class.getName());
   private static final byte[] NEW_LINE = {'\n'};
   private static final String AT = "{\"at\":\"";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);

   private final Path directory;
   private final Clock clock;
   private final Map<TeamSpaceId, ReentrantLock> locks = new ConcurrentHashMap<>();

   public FileAiUsageJournal(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
      Path file = file(teamSpaceId, FILE);
      ReentrantLock lock = lock(teamSpaceId);
      lock.lock();
      try {
         append(teamSpaceId, file, call);
         return true;
      } catch (IOException | RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "Cannot append to the AI usage journal {0}: {1}", file,
               failed.getClass().getSimpleName());
         return false;
      } finally {
         lock.unlock();
      }
   }

   @Override
   public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
      ReentrantLock lock = lock(teamSpaceId);
      lock.lock();
      try {
         for (Path file : List.of(file(teamSpaceId, PREVIOUS), file(teamSpaceId, FILE))) {
            if (Files.exists(file) && !Files.getLastModifiedTime(file).toInstant().isBefore(since)) {
               read(teamSpaceId, file, since, reader);
            }
         }
         return true;
      } catch (IOException | UncheckedIOException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Cannot read the AI usage journal of {0}: {1}", teamSpaceId.value(),
               unreadable.getClass().getSimpleName());
         return false;
      } finally {
         lock.unlock();
      }
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      if (!Files.isDirectory(directory)) {
         return List.of();
      }
      List<TeamSpaceId> spaces = new ArrayList<>();
      try (DirectoryStream<Path> folders = Files.newDirectoryStream(directory)) {
         for (Path folder : folders) {
            String name = folder.getFileName().toString();
            if (spaces.size() < SPACES && TeamSpaceId.isTeamSpace(name) && Files.exists(folder.resolve(FILE))) {
               spaces.add(new TeamSpaceId(name));
            }
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot list the AI usage journals of " + directory, e);
      }
      return List.copyOf(spaces);
   }

   private ReentrantLock lock(TeamSpaceId teamSpaceId) {
      return locks.computeIfAbsent(teamSpaceId, space -> new ReentrantLock());
   }

   private void append(TeamSpaceId teamSpaceId, Path file, AiCalled call) throws IOException {
      Files.createDirectories(file.getParent());
      byte[] line = (JSON.writeValueAsString(Line.of(clock.instant(), call)) + "\n").getBytes(StandardCharsets.UTF_8);
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.READ,
            StandardOpenOption.WRITE); FileLock fileLock = channel.lock()) {
         if (channel.size() > LARGEST_FILE) {
            rotate(file, file(teamSpaceId, PREVIOUS));
            channel.truncate(0);
         }
         channel.position(channel.size());
         if (!endsWithNewLine(channel)) {
            channel.write(ByteBuffer.wrap(NEW_LINE));
         }
         channel.write(ByteBuffer.wrap(line));
         channel.force(true);
      }
   }

   /**
    * The full file becomes the previous one, replaced at once so that a reader
    * never sees it half written.
    */
   private static void rotate(Path file, Path previous) throws IOException {
      Path copy = Files.createTempFile(file.getParent(), "ai-calls", ".tmp");
      Files.copy(file, copy, StandardCopyOption.REPLACE_EXISTING);
      Files.move(copy, previous, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
   }

   private static void read(TeamSpaceId teamSpaceId, Path file, Instant since, Consumer<AiCallEntry> reader)
         throws IOException {
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock fileLock = channel.lock(0, Long.MAX_VALUE, true)) {
         BufferedReader lines = new BufferedReader(Channels.newReader(channel, StandardCharsets.UTF_8.newDecoder()
               .onMalformedInput(CodingErrorAction.REPLACE).onUnmappableCharacter(CodingErrorAction.REPLACE), -1));
         for (String line = lines.readLine(); line != null; line = lines.readLine()) {
            if (!line.isBlank() && !keptBefore(line, since)) {
               entry(teamSpaceId, file, line).filter(entry -> !entry.at().isBefore(since)).ifPresent(reader);
            }
         }
      }
   }

   /**
    * Whether the line, as this journal writes it, starts with a time before this
    * one: such a line is not parsed. Any other line is.
    */
   static boolean keptBefore(String line, Instant since) {
      int end = line.indexOf('"', AT.length());
      if (!line.startsWith(AT) || end < 0) {
         return false;
      }
      try {
         return Instant.parse(line.substring(AT.length(), end)).isBefore(since);
      } catch (DateTimeParseException unreadable) {
         return false;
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

   private Path file(TeamSpaceId teamSpaceId, String name) {
      return directory.resolve(teamSpaceId.value()).resolve(name);
   }

   private static Optional<AiCallEntry> entry(TeamSpaceId teamSpaceId, Path file, String line) {
      try {
         return Optional.of(JSON.readValue(line, Line.class).entry(teamSpaceId));
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the AI usage journal {0}", file);
         return Optional.empty();
      }
   }

   /** One AI call as a line of the journal file. Additions only. */
   record Line(String at, String provider, String model, String skill, String input, int accepted, int asked,
         String reason) {
      static Line of(Instant at, AiCalled call) {
         return new Line(at.toString(), call.provider().identifier(), cut(call.model(), LONGEST_NAME),
               cut(call.skill(), LONGEST_SKILL), cut(call.input(), LONGEST_INPUT), call.score().accepted(),
               call.score().asked(), call.reason().text());
      }

      AiCallEntry entry(TeamSpaceId teamSpaceId) {
         return new AiCallEntry(teamSpaceId, Instant.parse(at),
               new AiCalled(new AiProvider(provider), cut(model, LONGEST_NAME), cut(skill, LONGEST_SKILL),
                     cut(input, LONGEST_INPUT), new AiScore(accepted, asked), AiCallReason.withText(reason)));
      }

      private static String cut(String text, int longest) {
         String given = Optional.ofNullable(text).orElse("");
         return given.length() <= longest ? given : given.substring(0, longest);
      }
   }
}
