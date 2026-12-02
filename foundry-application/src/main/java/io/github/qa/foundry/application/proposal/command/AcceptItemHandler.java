package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link AcceptItem}: the proposal accepts the item and is committed.
 */
public final class AcceptItemHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;

   public AcceptItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
   }

   public void handle(AcceptItem command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.accept(command.key());
      unitOfWork.commit(proposal);
   }
}
