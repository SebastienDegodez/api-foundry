package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ApproveProposal}: the proposal approves itself, or refuses
 * while an item awaits a decision, and is committed.
 */
public final class ApproveProposalHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;

   public ApproveProposalHandler(ProposalRepository proposals, UnitOfWork unitOfWork) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
   }

   public void handle(ApproveProposal command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.approve();
      unitOfWork.commit(proposal);
   }
}
