package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.Verdict;

/**
 * Handles {@link AcceptItem}: the proposal accepts the item and is committed;
 * the acceptance is journaled with its reviewer and time (E1.13).
 */
public final class AcceptItemHandler {
   private final ItemDecisions decisions;

   public AcceptItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock) {
      this.decisions = new ItemDecisions(proposals, unitOfWork, journal, clock);
   }

   public void handle(AcceptItem command) {
      decisions.decide(command.proposalId(), command.teamSpaceId(), command.key(), Verdict.accepted(),
            command.reviewer());
   }
}
