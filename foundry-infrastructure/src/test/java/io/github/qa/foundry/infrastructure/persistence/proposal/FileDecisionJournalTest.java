package io.github.qa.foundry.infrastructure.persistence.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.DecidedItem;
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
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.Instant;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The journal keeps every decision, in order, per team space, and a new journal
 * on the same directory reads them back: it survives a restart.
 */
class FileDecisionJournalTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId ORDERS = new TeamSpaceId("orders-team");

   @TempDir
   Path directory;

   @Test
   void readsBackEveryDecisionInOrderAfterARestart() {
      ProposalItemDecided rejected = decided("prix au maximum", Verdict.rejected(new DecisionReason("doublon")),
            "Karim", "2026-11-16T10:30:00Z");
      ProposalItemDecided corrected = decided("prix au minimum",
            Verdict.corrected(new DecisionReason("request.body.price: 0.01 → 0.10")), "Claire", "2026-11-16T10:40:00Z");
      ProposalItemDecided accepted = decided("prix au minimum", Verdict.accepted(), "Claire", "2026-11-16T10:42:00Z");
      FileDecisionJournal journal = new FileDecisionJournal(directory);
      journal.record(PAYMENTS, rejected);
      journal.record(PAYMENTS, corrected);
      journal.record(PAYMENTS, accepted);

      List<ProposalItemDecided> read = new FileDecisionJournal(directory).decisions(PAYMENTS);

      assertEquals(List.of(rejected, corrected, accepted), read);
   }

   @Test
   void aTeamSpaceReadsOnlyItsOwnJournal() {
      FileDecisionJournal journal = new FileDecisionJournal(directory);
      journal.record(ORDERS, decided("commande vide", Verdict.accepted(), "Claire", "2026-11-16T10:42:00Z"));

      assertEquals(List.of(), journal.decisions(PAYMENTS));
      assertEquals(1, journal.decisions(ORDERS).size());
   }

   @Test
   void ignoresAFieldItDoesNotKnow() throws IOException {
      append("{\"proposalId\":\"api-pastry-2.0\",\"operation\":\"GET /pastry/{name}\",\"itemName\":\"prix au maximum\","
            + "\"decision\":\"REJECTED\",\"reason\":\"doublon\",\"reviewer\":\"Karim\","
            + "\"decidedAt\":\"2026-11-16T10:30:00Z\",\"score\":0.92}");

      assertEquals(List.of(decided("prix au maximum", Verdict.rejected(new DecisionReason("doublon")), "Karim",
            "2026-11-16T10:30:00Z")), new FileDecisionJournal(directory).decisions(PAYMENTS));
   }

   @Test
   void skipsALineWhoseDecisionItDoesNotKnow() throws IOException {
      append("{\"proposalId\":\"api-pastry-2.0\",\"operation\":\"GET /pastry/{name}\",\"itemName\":\"prix au maximum\","
            + "\"decision\":\"DEFERRED\",\"reason\":\"\",\"reviewer\":\"Karim\",\"decidedAt\":\"2026-11-16T10:30:00Z\"}");
      ProposalItemDecided accepted = recordAcceptance();

      assertEquals(List.of(accepted), new FileDecisionJournal(directory).decisions(PAYMENTS));
   }

   @Test
   void skipsATornLine() throws IOException {
      append("{\"proposalId\":\"api-pastry-2.0\",\"operat");
      ProposalItemDecided accepted = recordAcceptance();

      assertEquals(List.of(accepted), new FileDecisionJournal(directory).decisions(PAYMENTS));
   }

   private ProposalItemDecided recordAcceptance() {
      ProposalItemDecided accepted = decided("prix au minimum", Verdict.accepted(), "Claire", "2026-11-16T10:42:00Z");
      new FileDecisionJournal(directory).record(PAYMENTS, accepted);
      return accepted;
   }

   private void append(String line) throws IOException {
      Path file = directory.resolve(PAYMENTS.value()).resolve("decisions.jsonl");
      Files.createDirectories(file.getParent());
      Files.writeString(file, line + "\n", StandardCharsets.UTF_8, StandardOpenOption.CREATE,
            StandardOpenOption.APPEND);
   }

   private static ProposalItemDecided decided(String example, Verdict verdict, String reviewer, String time) {
      return new ProposalItemDecided(
            new DecidedItem(new ProposalId("api-pastry-2.0"),
                  new ReviewItemKey(new OperationKey("GET /pastry/{name}"), new ItemName(example))),
            new Ruling(verdict, new DecisionStamp(new Reviewer(reviewer), Instant.parse(time))));
   }
}
