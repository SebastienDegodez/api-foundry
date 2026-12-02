package io.github.qa.foundry.infrastructure.persistence.teamcontext;

import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.teamcontext.port.SetupJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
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

/**
 * The audit of first launches (E5.6, §11 Audit), beside the decision journal:
 * one JSON object per line in {@code <directory>/<team space>/setups.jsonl},
 * appended under an exclusive file lock, never rewritten: when ({@code setAt}),
 * who ({@code author}) and what (repository, contract files, delivery, Microcks
 * URL or {@code skipped}).
 */
public final class FileSetupJournal implements SetupJournal {
   private static final String FILE = "setups.jsonl";
   private static final ObjectMapper JSON = new ObjectMapper();
   private final Path directory;
   private final Clock clock;

   public FileSetupJournal(Path directory, Clock clock) {
      this.directory = directory;
      this.clock = clock;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) {
      Path file = directory.resolve(teamSpaceId.value()).resolve(FILE);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(clock, author, setup)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
               StandardOpenOption.APPEND); FileLock lock = channel.lock()) {
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the setup journal " + file, e);
      }
   }

   /** One first launch as a line of the journal file. Additions only. */
   record Line(String setAt, String author, String repository, String contractFiles, String delivery, String microcks) {
      static Line of(Clock clock, SetupAuthor author, TeamSetup setup) {
         return new Line(clock.instant().toString(), author.name(), setup.contracts().repository().value(),
               setup.contracts().files().value(), setup.delivery().channel().identifier(),
               setup.delivery().microcks().map(link -> link.address().toString()).orElse("skipped"));
      }
   }
}
