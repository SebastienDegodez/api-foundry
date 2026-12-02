package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;

/**
 * Handles {@link OpenPullRequest} (E1.5, P-I7). A base repository the team
 * space's settings do not allow is refused first, as one the forge does not
 * reach ({@code ForgeRepositoryNotFound}), so the answer never tells whether
 * another team's repository exists and nothing is approved (§11 Isolation).
 * Then the proposal is approved through the delivery gate when nobody approved
 * it yet (refused while an item awaits a decision or a check fails, before the
 * forge is asked) and committed; then the forge opens the pull request of the
 * approved snapshot onto the base branch, from the proposal's own branch. A
 * refusal of the forge leaves the approval as it is.
 */
public final class OpenPullRequestHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DeliveryGate gate;
   private final PullRequestForge forge;
   private final RepositoryAccess access;

   public OpenPullRequestHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge, RepositoryAccess access) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.gate = gate;
      this.forge = forge;
      this.access = access;
   }

   public OpenedPullRequest handle(OpenPullRequest command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      if (!access.allows(command.teamSpaceId(), command.base().repository())) {
         throw new ForgeRepositoryNotFound(command.base());
      }
      ApprovedSnapshot snapshot = gate.approvedForDelivery(proposal, command.teamSpaceId());
      unitOfWork.commit(proposal);
      return forge.open(PullRequestDelivery.of(command.base(), command.proposalId(), snapshot));
   }
}
