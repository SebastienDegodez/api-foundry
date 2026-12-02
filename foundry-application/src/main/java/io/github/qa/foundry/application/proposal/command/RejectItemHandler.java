package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.Verdict;

/**
 * Handles {@link RejectItem}: the proposal rejects the item and is committed;
 * the rejection is journaled with its reviewer, reason and time (E1.13).
 */
public final class RejectItemHandler {
   private final ItemDecisions decisions;

   public RejectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock) {
      this.decisions = new ItemDecisions(proposals, unitOfWork, journal, clock);
   }

   public void handle(RejectItem command) {
      decisions.decide(command.proposalId(), command.teamSpaceId(), command.key(), Verdict.rejected(command.reason()),
            command.reviewer());
   }
}
