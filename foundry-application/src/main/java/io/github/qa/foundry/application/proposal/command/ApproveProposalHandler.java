package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;

/**
 * Handles {@link ApproveProposal}: the proposal approves itself, or refuses
 * while an item awaits a decision, and is committed; the examples of rejected
 * items are taken out of what it delivers (E1.13).
 */
public final class ApproveProposalHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final RejectionFilter rejectionFilter;

   public ApproveProposalHandler(ProposalRepository proposals, UnitOfWork unitOfWork, RejectionFilter rejectionFilter) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.rejectionFilter = rejectionFilter;
   }

   public void handle(ApproveProposal command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.approve(rejectionFilter);
      unitOfWork.commit(proposal);
   }
}
