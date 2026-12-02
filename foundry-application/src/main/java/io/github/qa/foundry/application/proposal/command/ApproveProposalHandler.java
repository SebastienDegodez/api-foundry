package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.CheckReport;
import java.util.List;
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
   private final DeliveryChecks checks;

   public ApproveProposalHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryChecks checks) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.checks = checks;
   }

   public void handle(ApproveProposal command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.approve(new CheckReport(List.of()));
      unitOfWork.commit(proposal);
   }
}
