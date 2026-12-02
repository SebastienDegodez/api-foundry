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
import java.nio.file.Path;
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
      ProposalItemDecided accepted = decided("prix au minimum", Verdict.accepted(), "Claire", "2026-11-16T10:42:00Z");
      FileDecisionJournal journal = new FileDecisionJournal(directory);
      journal.record(PAYMENTS, rejected);
      journal.record(PAYMENTS, accepted);

      List<ProposalItemDecided> read = new FileDecisionJournal(directory).decisions(PAYMENTS);

      assertEquals(List.of(rejected, accepted), read);
   }

   @Test
   void aTeamSpaceReadsOnlyItsOwnJournal() {
      FileDecisionJournal journal = new FileDecisionJournal(directory);
      journal.record(ORDERS, decided("commande vide", Verdict.accepted(), "Claire", "2026-11-16T10:42:00Z"));

      assertEquals(List.of(), journal.decisions(PAYMENTS));
      assertEquals(1, journal.decisions(ORDERS).size());
   }

   private static ProposalItemDecided decided(String example, Verdict verdict, String reviewer, String time) {
      return new ProposalItemDecided(
            new DecidedItem(new ProposalId("api-pastry-2.0"),
                  new ReviewItemKey(new OperationKey("GET /pastry/{name}"), new ItemName(example))),
            new Ruling(verdict, new DecisionStamp(new Reviewer(reviewer), Instant.parse(time))));
   }
}
