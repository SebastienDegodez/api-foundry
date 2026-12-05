package io.github.qa.foundry.infrastructure.persistence.proposal;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.domain.proposal.ChangedContract;
import io.github.qa.foundry.domain.proposal.ContractChange;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered.DeliveredBy;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.PullRequestAddress;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.ByteBuffer;
import java.nio.channels.FileChannel;
import java.nio.channels.FileLock;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.List;
import java.util.Optional;

/**
 * The contract changes journal of each team space, kept on disk so that it
 * survives a restart (E1.13, PRD §11 Audit): one JSON object per line in
 * {@code <directory>/<team space>/contract-changes.jsonl}, appended, never
 * rewritten, under an exclusive file lock for an append and a shared one for a
 * read. A line it cannot read (torn, or written by a later version) is skipped
 * with a warning; unknown fields are ignored. A team space reads only its own
 * file (§11 Isolation).
 */
public final class FileContractChangeJournal implements ContractChangeJournal {
   private static final System.Logger LOG = System.getLogger(FileContractChangeJournal.class.getName());
   private static final String FILE = "contract-changes.jsonl";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FileContractChangeJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(delivered)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
               StandardOpenOption.APPEND); FileLock lock = channel.lock()) {
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the contract changes journal " + file, e);
      }
   }

   @Override
   public synchronized List<ContractChangeDelivered> deliveries(TeamSpaceId teamSpaceId) {
      Path file = file(teamSpaceId);
      if (!Files.exists(file)) {
         return List.of();
      }
      try (FileChannel channel = FileChannel.open(file, StandardOpenOption.READ);
            FileLock lock = channel.lock(0, Long.MAX_VALUE, true)) {
         ByteBuffer content = ByteBuffer.allocate(Math.toIntExact(channel.size()));
         while (content.hasRemaining() && channel.read(content) >= 0) {
            // reads the whole file under the shared lock
         }
         return new String(content.array(), 0, content.position(), StandardCharsets.UTF_8).lines()
               .filter(line -> !line.isBlank()).flatMap(line -> delivered(file, line).stream()).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the contract changes journal " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FILE);
   }

   private static Optional<ContractChangeDelivered> delivered(Path file, String line) {
      try {
         return Optional.of(JSON.readValue(line, Line.class).delivered());
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the contract changes journal {0}: {1}",
               file, unreadable.getMessage());
         return Optional.empty();
      }
   }

   /** One delivery as a line of the journal file. Additions only. */
   record Line(String change, String file, String address, String reviewer, String deliveredAt) {
      static Line of(ContractChangeDelivered delivered) {
         return new Line(delivered.changed().change().text(), delivered.changed().file().value(),
               delivered.delivered().address().value(), delivered.delivered().stamp().reviewer().name(),
               delivered.delivered().stamp().decidedAt().toString());
      }

      ContractChangeDelivered delivered() {
         return new ContractChangeDelivered(
               new ChangedContract(ContractChange.withText(change), new DocumentPath(file)),
               new DeliveredBy(new PullRequestAddress(address),
                     new DecisionStamp(new Reviewer(reviewer), Instant.parse(deliveredAt))));
      }
   }
}
