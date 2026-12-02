package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;

/**
 * Handles {@link ApproveProposal}: the checks of E1.10 run on what the proposal
 * would deliver, without the examples of rejected items (E1.13); the proposal
 * approves itself, or refuses while an item awaits a decision or a check failed
 * (P-I5), and is committed.
 */
public final class ApproveProposalHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final RejectionFilter rejectionFilter;
   private final DeliveryChecks checks;

   public ApproveProposalHandler(ProposalRepository proposals, UnitOfWork unitOfWork, RejectionFilter rejectionFilter,
         DeliveryChecks checks) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.rejectionFilter = rejectionFilter;
      this.checks = checks;
   }

   public void handle(ApproveProposal command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.approve(rejectionFilter, checks.check(proposal.deliveryCandidate(rejectionFilter)));
      unitOfWork.commit(proposal);
   }
}
