package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ExampleCorrector;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link CorrectItem}: the proposal corrects the value in the item and
 * in its example, through the {@link ExampleCorrector}, and is committed; the
 * correction is journaled with its reviewer, the value it replaced and its time
 * (E1.13, E5.1).
 */
public final class CorrectItemHandler {
   private final ItemDecisions decisions;
   private final ExampleCorrector corrector;

   public CorrectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ExampleCorrector corrector) {
      this.decisions = new ItemDecisions(proposals, unitOfWork, journal, clock);
      this.corrector = corrector;
   }

   public void handle(CorrectItem command) {
      decisions.take(command.proposalId(), command.teamSpaceId(), command.reviewer(),
            (proposal, stamp) -> proposal.correct(command.key(), command.correction(), stamp, corrector));
   }
}
