package io.github.qa.foundry.application.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.PullRequestTrace;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * A journal that cannot keep the opening of a pull request (E1.13) never undoes
 * it: the pull request exists on the forge, so the person still gets its
 * address (E1.5); the failure is logged.
 */
class PullRequestTraceTest {
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e-41d0");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final URI ADDRESS = URI.create("https://github.com/payments/order-api/pull/42");

   @Test
   void anOpeningTheJournalCannotKeepStillAnswersThePullRequest() {
      InMemoryProposalRepository proposals = new InMemoryProposalRepository();
      ReviewItemDraft nominal = new ReviewItemDraft(new OperationKey("POST /orders"), "nominal", "nominal");
      new SubmitProposalHandler(proposals::save)
            .handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "Order API", "1.3", "order-api-1.3",
                  List.of(new SubmittedFile("examples/order-api-1.3.examples.yaml", "kind: APIExamples\n")),
                  List.of(nominal)));
      new AcceptItemHandler(proposals, proposals::save, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .handle(new AcceptItem(PROPOSAL, PAYMENTS,
                  new ReviewItemKey(nominal.operation(), new ItemName(nominal.itemName())), new Reviewer("Lina")));
      List<ProposalItemDecided> asked = new ArrayList<>();
      RepositoryBranch main = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main");
      DecisionJournal full = new DecisionJournal() {
         @Override
         public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
            asked.add(decided);
            throw new IllegalStateException("journal full");
         }

         @Override
         public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
            return List.of();
         }
      };
      OpenPullRequestHandler open = new OpenPullRequestHandler(proposals, proposals::save,
            DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()),
            delivery -> new OpenedPullRequest(ADDRESS, delivery.branch()),
            AdminBindings.declaredAndBound(teamSpace -> new AllowedRepositories(List.of(main.repository()))),
            new IdentifyRepositoryOwnerHandler(RepositoryOwners::none), opened -> {
            }, new PullRequestTrace(full, new FixedDecisionClock()));

      OpenedPullRequest opened = open.handle(new OpenPullRequest(PROPOSAL, PAYMENTS, main, new Reviewer("Lina")));

      assertEquals(ADDRESS, opened.address());
      assertEquals(1, asked.size(), "the journal was asked to keep the opening");
   }
}
