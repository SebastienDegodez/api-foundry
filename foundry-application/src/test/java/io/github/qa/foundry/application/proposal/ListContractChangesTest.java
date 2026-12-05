package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.decisionjournal.InMemoryContractChangeJournal;
import io.github.qa.foundry.application.proposal.query.ListContractChanges;
import io.github.qa.foundry.application.proposal.query.ListContractChangesHandler;
import io.github.qa.foundry.domain.proposal.ChangedContract;
import io.github.qa.foundry.domain.proposal.ContractChange;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered.DeliveredBy;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.DocumentPath;
import io.github.qa.foundry.domain.proposal.PullRequestAddress;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The contract changes of a team space, most recent first (E1.13, §11
 * Isolation).
 */
class ListContractChangesTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private final InMemoryContractChangeJournal journal = new InMemoryContractChangeJournal();
   private final ListContractChangesHandler list = new ListContractChangesHandler(journal);

   @Test
   void listsTheMostRecentOpeningFirstByTheTimeItWasOpenedAt() {
      journal.record(PAYMENTS, delivered(ContractChange.CORRECTION, "pull/1", "2026-12-04T09:00:00Z"));
      journal.record(PAYMENTS, delivered(ContractChange.UPDATE, "pull/3", "2026-12-04T11:00:00Z"));
      journal.record(PAYMENTS, delivered(ContractChange.UPDATE, "pull/2", "2026-12-04T10:00:00Z"));

      assertEquals(List.of("pull/3", "pull/2", "pull/1"), addresses(PAYMENTS));
   }

   @Test
   void listsNothingOfAnotherTeamSpace() {
      journal.record(PAYMENTS, delivered(ContractChange.CORRECTION, "pull/1", "2026-12-04T09:00:00Z"));

      assertEquals(List.of(), addresses(new TeamSpaceId("claims-team")));
   }

   private List<String> addresses(TeamSpaceId teamSpace) {
      return list.handle(new ListContractChanges(teamSpace)).deliveries().stream()
            .map(delivered -> delivered.delivered().address().value()).toList();
   }

   private static ContractChangeDelivered delivered(ContractChange change, String address, String at) {
      return new ContractChangeDelivered(new ChangedContract(change, new DocumentPath("openapi.yaml")), new DeliveredBy(
            new PullRequestAddress(address), new DecisionStamp(new Reviewer("ines"), Instant.parse(at))));
   }
}
