package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ProposalNoteDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.ScenarioDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTraces;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTracesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContract;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContractHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioTraceReport;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The rules of the Gherkin coverage the acceptance scenario does not pin down
 * (E1.3, E1.13, E5.2): a scenario whose only example is rejected is read but no
 * longer traced, two rows of one scenario count once, a linked scenario that
 * gives no example is read, a note of another reason counts no scenario; a
 * proposal whose producer gave no contract tells none.
 */
class ScenarioTracesTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-scenario-traces");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final OperationKey ORDER = new OperationKey("POST /orders");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();

   @Test
   void aRejectedScenarioIsReadButNoLongerTracedAndTwoRowsOfOneScenarioCountOnce() {
      new SubmitProposalHandler(proposals::save).handle(
            new SubmitProposal(PROPOSAL.value(), PAYMENTS, "Pastry Orders", "1.0", "pastry-orders-1.0", List.of(),
                  List.of(scenarioItem("commander-1", "commander"), scenarioItem("commander-2", "commander"),
                        scenarioItem("annuler", "annuler"), new ReviewItemDraft(ORDER, "nominal", "nominal")),
                  List.of(), List.of(),
                  List.of(new ProposalNoteDraft("UncoveredScenario", List.of("orders.feature#suivre")),
                        new ProposalNoteDraft("ScenarioWithoutExample", List.of("orders.feature#rembourser")),
                        new ProposalNoteDraft("UnusedDictionary", List.of("vat-numbers.yaml", "vatNumber")))));
      new RejectItemHandler(proposals, proposals::save, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .handle(new RejectItem(PROPOSAL, PAYMENTS, new ReviewItemKey(ORDER, new ItemName("annuler")),
                  new Reviewer("Claire"), new DecisionReason("doublon")));

      ScenarioTraceReport report = new ReportScenarioTracesHandler(proposals)
            .handle(new ReportScenarioTraces(PROPOSAL, PAYMENTS));

      assertEquals(new ScenarioTraceReport(1, 4), report);
      assertEquals(Optional.empty(),
            new RetrieveSourceContractHandler(proposals).handle(new RetrieveSourceContract(PROPOSAL, PAYMENTS)));
   }

   private static ReviewItemDraft scenarioItem(String name, String scenario) {
      return new ReviewItemDraft(ORDER, name, "gherkin", Optional.empty(), List.of(), List.of(),
            Optional.of(new ScenarioDraft("orders.feature#" + scenario, "tag")));
   }
}
