package io.github.qa.foundry.infrastructure.persistence.proposal;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.DecidedItem;
import io.github.qa.foundry.domain.proposal.Decision;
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
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.List;

/**
 * The decision journal of each team space, kept on disk so that it survives a
 * restart (E1.13, PRD §11 Audit): one JSON object per line in
 * {@code <directory>/<team space>/decisions.jsonl}, appended, never rewritten.
 * A team space reads only its own file (§11 Isolation).
 */
public final class FileDecisionJournal implements DecisionJournal {
   private static final String FILE = "decisions.jsonl";
   private final Path directory;
   private final ObjectMapper json = new ObjectMapper();

   public FileDecisionJournal(Path directory) {
      this.directory = directory;
   }

   @Override
   public synchronized void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
      Path file = file(teamSpaceId);
      try {
         Files.createDirectories(file.getParent());
         Files.writeString(file, json.writeValueAsString(Line.of(decided)) + "\n", StandardCharsets.UTF_8,
               StandardOpenOption.CREATE, StandardOpenOption.APPEND);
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
      try {
         return Files.readAllLines(file, StandardCharsets.UTF_8).stream().filter(line -> !line.isBlank())
               .map(this::decided).toList();
      } catch (IOException e) {
         throw new UncheckedIOException("Cannot read the decision journal " + file, e);
      }
   }

   private Path file(TeamSpaceId teamSpaceId) {
      return directory.resolve(teamSpaceId.value()).resolve(FILE);
   }

   private ProposalItemDecided decided(String line) {
      try {
         return json.readValue(line, Line.class).decided();
      } catch (JsonProcessingException e) {
         throw new UncheckedIOException("Unreadable line of the decision journal: " + line, e);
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
               new Ruling(new Verdict(Decision.valueOf(decision), new DecisionReason(reason)),
                     new DecisionStamp(new Reviewer(reviewer), Instant.parse(decidedAt))));
      }
   }
}
