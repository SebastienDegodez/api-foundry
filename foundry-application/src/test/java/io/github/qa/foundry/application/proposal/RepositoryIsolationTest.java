package io.github.qa.foundry.application.proposal;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.command.OpenPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalDescription;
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
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A team space opens pull requests only into the repositories its settings
 * allow (E1.5, §11 Isolation): any other is refused as a repository the forge
 * does not reach, before anything is approved, committed or sent to the forge.
 */
class RepositoryIsolationTest {
   private static final ProposalId PROPOSAL = new ProposalId("proposal-1");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @Test
   void aRepositoryTheTeamSpaceDoesNotAllowIsNotReachedAndNothingIsApproved() {
      Proposal proposal = Proposal.submit(PROPOSAL, CLAIMS,
            new ProposedContent(
                  new ProposalSubject(ApiIdentity.of("Claims API", "1.0"), new FileStem("claims-api-1.0")),
                  new ProposedFiles(List.of()), new CoverageReport(List.of())),
            List.of());
      List<Object> sent = new ArrayList<>();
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
            sent.add(saved);
         }
      };
      RepositoryBranch payments = RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main");
      OpenPullRequestHandler open = new OpenPullRequestHandler(proposals, sent::add,
            DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()), delivery -> {
               sent.add(delivery);
               throw new AssertionError("nothing is sent to the forge");
            }, AdminBindings.declaredAndBound(teamSpace -> AllowedRepositories.none()),
            new IdentifyRepositoryOwnerHandler(RepositoryOwners::none));

      ForgeRepositoryNotFound refusal = assertThrows(ForgeRepositoryNotFound.class,
            () -> open.handle(new OpenPullRequest(PROPOSAL, CLAIMS, payments, new Reviewer("Claire"))));

      assertEquals(payments, refusal.base());
      assertEquals(List.of(), sent, "nothing committed nor sent");
      assertFalse(approved(proposal), "the proposal is not approved");
   }

   private static boolean approved(Proposal proposal) {
      List<Boolean> approved = new ArrayList<>();
      proposal.describeTo(new ProposalDescription() {
         @Override
         public void approved(boolean isApproved) {
            approved.add(isApproved);
         }
      });
      return approved.get(0);
   }
}
