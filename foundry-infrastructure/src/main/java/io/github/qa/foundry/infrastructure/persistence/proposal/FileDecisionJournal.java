package io.github.qa.foundry.infrastructure.persistence.proposal;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.DecidedItem;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.domain.shared.OperationKey;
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
 * The decision journal of each team space, kept on disk so that it survives a
 * restart (E1.13, PRD §11 Audit): one JSON object per line in
 * {@code <directory>/<team space>/decisions.jsonl}, appended, never rewritten.
 * Several replicas may share the directory: each append holds an exclusive file
 * lock and each read a shared one, so lines never interleave. A line it cannot
 * read (torn, or written by a later version with a decision it does not know)
 * is skipped with a warning; unknown fields are ignored. A team space reads
 * only its own file (§11 Isolation).
 */
public final class FileDecisionJournal implements DecisionJournal {
   private static final System.Logger LOG = System.getLogger(FileDecisionJournal.class.getName());
   private static final String FILE = "decisions.jsonl";
   private static final ObjectMapper JSON = new ObjectMapper()
         .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);
   private final Path directory;

   public FileDecisionJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         byte[] line = (JSON.writeValueAsString(Line.of(decided)) + "\n").getBytes(StandardCharsets.UTF_8);
         try (FileChannel channel = FileChannel.open(file, StandardOpenOption.CREATE, StandardOpenOption.WRITE,
               StandardOpenOption.APPEND); FileLock lock = channel.lock()) {
            channel.write(ByteBuffer.wrap(line));
            channel.force(true);
         }
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot append to the decision journal " + file, e);
      }
   }

   @Override
   public synchronized List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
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
               .filter(line -> !line.isBlank()).flatMap(line -> decided(file, line).stream()).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the decision journal " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FILE);
   }

   private static Optional<ProposalItemDecided> decided(Path file, String line) {
      try {
         return Optional.of(JSON.readValue(line, Line.class).decided());
      } catch (JsonProcessingException | RuntimeException unreadable) {
         LOG.log(System.Logger.Level.WARNING, "Skipped an unreadable line of the decision journal {0}: {1}", file,
               unreadable.getMessage());
         return Optional.empty();
      }
   }

   /** One decision as a line of the journal file. Additions only. */
   record Line(String proposalId, String operation, String itemName, String decision, String reason, String reviewer,
         String decidedAt) {
      static Line of(ProposalItemDecided decided) {
         DecidedItem item = decided.item();
         Ruling ruling = decided.ruling();
         return new Line(item.proposalId().value(), item.key().operation().value(), item.key().itemName().value(),
               ruling.verdict().decision().name(), ruling.verdict().reason().text(), ruling.stamp().reviewer().name(),
               ruling.stamp().decidedAt().toString());
      }

      ProposalItemDecided decided() {
         return new ProposalItemDecided(
               new DecidedItem(new ProposalId(proposalId),
                     new ReviewItemKey(new OperationKey(operation), new ItemName(itemName))),
               new Ruling(new Verdict(VerdictKind.valueOf(decision), new DecisionReason(reason)),
                     new DecisionStamp(new Reviewer(reviewer), Instant.parse(decidedAt))));
      }
   }
}
