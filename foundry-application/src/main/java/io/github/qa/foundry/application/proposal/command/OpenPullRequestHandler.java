package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;

/**
 * Handles {@link OpenPullRequest} (E1.5, P-I7): the proposal is approved
 * through the delivery gate when nobody approved it yet (refused while an item
 * awaits a decision or a check fails, before the forge is asked) and committed;
 * then the forge opens the pull request of the approved snapshot onto the base
 * branch. A refusal of the forge leaves the approval as it is.
 */
public final class OpenPullRequestHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DeliveryGate gate;
   private final PullRequestForge forge;

   public OpenPullRequestHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.gate = gate;
      this.forge = forge;
   }

   public OpenedPullRequest handle(OpenPullRequest command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      ApprovedSnapshot snapshot = gate.approvedForDelivery(proposal, command.teamSpaceId());
      unitOfWork.commit(proposal);
      return forge.open(new PullRequestDelivery(command.base(), snapshot));
   }
}
