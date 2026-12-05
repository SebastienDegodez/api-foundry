package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.PullRequestRefused;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A pull request the forge refuses for a reason of its own (E1.5) reaches the
 * person as that refusal, naming the forge and the branch it was refused from.
 */
class ForgeRefusalTest {
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e-41d0");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @Test
   void aPullRequestTheForgeRefusesIsToldWithItsForgeAndBranch() {
      Proposal proposal = Proposal.submit(PROPOSAL, PAYMENTS,
            new ProposedContent(new ProposalSubject(ApiIdentity.of("Order API", "1.3"), new FileStem("order-api-1.3")),
                  new ProposedFiles(List.of()), new CoverageReport(List.of())),
            List.of());
      ProposalRepository proposals = new ProposalRepository() {
         @Override
         public java.util.List<Proposal> allIn(TeamSpaceId teamSpaceId) {
            return java.util.List.of();
         }

         @Override
         public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
            return Optional.of(proposal);
         }

         @Override
         public void save(Proposal saved) {
            // Kept in memory.
         }
      };
      RepositoryBranch main = RepositoryBranch.of(Forge.AZURE_DEVOPS, "contoso/Payments/order-api", "main");
      OpenPullRequestHandler open = new OpenPullRequestHandler(proposals, saved -> {
      }, DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()), delivery -> {
         throw new PullRequestRefused(Forge.AZURE_DEVOPS, delivery.branch());
      }, AdminBindings.declaredAndBound(teamSpace -> new AllowedRepositories(List.of(main.repository()))),
            new IdentifyRepositoryOwnerHandler(RepositoryOwners::none));

      PullRequestRefused refusal = assertThrows(PullRequestRefused.class,
            () -> open.handle(new OpenPullRequest(PROPOSAL, PAYMENTS, main, new Reviewer("Karim"))));

      assertEquals(Forge.AZURE_DEVOPS, refusal.forge());
      assertEquals("foundry/order-api-1.3-7f3a9c2e", refusal.branch().value());
   }
}
