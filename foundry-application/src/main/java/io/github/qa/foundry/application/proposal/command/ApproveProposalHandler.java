package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ApproveProposal}: the proposal approves itself through the
 * delivery gate, refused while an item awaits a decision (P-I1) or a check of
 * what would leave fails (P-I5), freezing exactly what the checks read, and is
 * committed.
 */
public final class ApproveProposalHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DeliveryGate gate;

   public ApproveProposalHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.gate = gate;
   }

   public void handle(ApproveProposal command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      gate.approve(proposal, command.teamSpaceId());
      unitOfWork.commit(proposal);
   }
}
