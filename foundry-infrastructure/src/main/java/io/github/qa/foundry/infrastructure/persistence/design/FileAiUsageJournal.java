package io.github.qa.foundry.infrastructure.persistence.design;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.AiCallEntry;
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
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The AI calls of each team space, kept on disk (§11 Audit, §11 Isolation): one
 * JSON object per line in {@code <directory>/<team space>/ai-calls.jsonl},
 * stamped with the time it is kept, appended under an exclusive file lock
 * (several replicas share the directory). Bounded: an append that finds the
 * file beyond {@value #LARGEST_FILE} bytes first makes it
 * {@code ai-calls.previous.jsonl}, dropping the one before, so a team space
 * keeps at most twice that; a call's input is cut at {@value #LONGEST_INPUT}
 * characters, its model and skill at {@value #LONGEST_NAME}. Read under a
 * shared lock, streaming the lines of both files, it keeps at most the
 * {@value #LATEST} latest calls; a line it cannot read is skipped with a
 * warning. A team space reads only its own files; the team spaces with a
 * journal are the folders of the directory named as a team space, at most
 * {@value #SPACES}.
 */
public final class FileAiUsageJournal implements AiUsageJournal {
   static final String FILE = "ai-calls.jsonl";
   static final String PREVIOUS = "ai-calls.previous.jsonl";
   static final long LARGEST_FILE = 4L * 1024 * 1024;
   static final int LATEST = 1000;
   static final int LONGEST_INPUT = 2000;
   static final int LONGEST_NAME = 64;
   static final int SPACES = 1000;
   private static final System.Logger LOG = System.getLogger(FileAiUsageJournal.class.getName());
   private static final byte[] NEW_LINE = {'\n'};
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);

   private final Path directory;
   private final Clock clock;

   public FileAiUsageJournal(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, AiCalled call) {
      Path file = file(teamSpaceId, FILE);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(clock.instant(), call)) + "\n")
               .getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.READ,
               StandardOpenOption.WRITE); FileLock lock = channel.lock()) {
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
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the AI usage journal " + file, e);
      }
   }

   @Override
   public synchronized List<AiCallEntry> calls(TeamSpaceId teamSpaceId) {
      Deque<AiCallEntry> latest = new ArrayDeque<>();
      Stream.of(file(teamSpaceId, PREVIOUS), file(teamSpaceId, FILE)).filter(Files::exists)
            .forEach(file -> read(teamSpaceId, file, latest));
      return List.copyOf(latest);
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

   /**
    * The full file becomes the previous one, replaced at once so that a reader
    * never sees it half written.
    */
   private static void rotate(Path file, Path previous) throws IOException {
      Path copy = Files.createTempFile(file.getParent(), "ai-calls", ".tmp");
      Files.copy(file, copy, StandardCopyOption.REPLACE_EXISTING);
      Files.move(copy, previous, StandardCopyOption.ATOMIC_MOVE, StandardCopyOption.REPLACE_EXISTING);
   }

   private static void read(TeamSpaceId teamSpaceId, Path file, Deque<AiCallEntry> latest) {
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         BufferedReader reader = new BufferedReader(Channels.newReader(channel, StandardCharsets.UTF_8.newDecoder()
               .onMalformedInput(CodingErrorAction.REPLACE).onUnmappableCharacter(CodingErrorAction.REPLACE), -1));
         reader.lines().filter(line -> !line.isBlank()).flatMap(line -> entry(teamSpaceId, file, line).stream())
               .forEach(entry -> keep(latest, entry));
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the AI usage journal " + file, e);
      } catch (UncheckedIOException e) {
         throw new UncheckedIOException("Cannot read the AI usage journal " + file, e.getCause());
      }
   }

   private static void keep(Deque<AiCallEntry> latest, AiCallEntry entry) {
      latest.addLast(entry);
      if (latest.size() > LATEST) {
         latest.removeFirst();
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
   record Line(String at, String provider, String model, String skill, String input, int accepted, int asked) {
      static Line of(Instant at, AiCalled call) {
         return new Line(at.toString(), call.provider().identifier(), cut(call.model(), LONGEST_NAME),
               cut(call.skill(), LONGEST_NAME), cut(call.input(), LONGEST_INPUT), call.score().accepted(),
               call.score().asked());
      }

      AiCallEntry entry(TeamSpaceId teamSpaceId) {
         return new AiCallEntry(teamSpaceId, Instant.parse(at),
               new AiCalled(new AiProvider(provider), cut(model, LONGEST_NAME), cut(skill, LONGEST_NAME),
                     cut(input, LONGEST_INPUT), new AiScore(accepted, asked)));
      }

      private static String cut(String text, int longest) {
         String given = Optional.ofNullable(text).orElse("");
         return given.length() <= longest ? given : given.substring(0, longest);
      }
   }
}
