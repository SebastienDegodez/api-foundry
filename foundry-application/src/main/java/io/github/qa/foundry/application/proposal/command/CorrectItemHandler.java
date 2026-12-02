package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link CorrectItem}: the proposal holds the value against the
 * contract and corrects it in the item and in its example, through the
 * {@link ExampleEditing} (E5.5), and is committed; the correction is journaled
 * with its reviewer, the value it replaced and its time (E1.13, E5.1).
 */
public final class CorrectItemHandler {
   private final ItemDecisions decisions;
   private final ExampleEditing editing;

   public CorrectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ExampleEditing editing) {
      this.decisions = new ItemDecisions(proposals, unitOfWork, journal, clock);
      this.editing = editing;
   }

   public void handle(CorrectItem command) {
      decisions.take(command.proposalId(), command.teamSpaceId(), command.reviewer(),
            (proposal, stamp) -> proposal.correct(command.key(), command.correction(), stamp, editing));
   }
}
