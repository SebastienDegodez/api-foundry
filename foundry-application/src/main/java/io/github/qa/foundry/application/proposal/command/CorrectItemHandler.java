package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ExampleEditing;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrection;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;

/**
 * Handles {@link CorrectItem}: the proposal holds the value against the
 * contract and corrects it in the item and in its example, through the
 * {@link ExampleEditing} (E5.5), and is committed; the correction is journaled
 * with its reviewer, the value it replaced and its time (E1.13, E5.1); then the
 * team memory learns the value written (E4.2, Team context's
 * {@code RememberCorrection}).
 */
public final class CorrectItemHandler {
   private static final System.Logger LOG = System.getLogger(CorrectItemHandler.class.getName());
   private final ItemDecisions decisions;
   private final CorrectionEffects effects;

   public CorrectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ExampleEditing editing) {
      this(proposals, unitOfWork, journal, clock, editing, new RememberCorrectionHandler(MemoryJournal.none()));
   }

   /**
    * The same correction, which then teaches the team memory of Team context
    * (E4.2).
    */
   public CorrectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ExampleEditing editing, RememberCorrectionHandler memory) {
      this.decisions = new ItemDecisions(proposals, unitOfWork, journal, clock);
      this.effects = new CorrectionEffects(editing, memory);
   }

   public void handle(CorrectItem command) {
      decisions.take(command.proposalId(), command.teamSpaceId(), command.reviewer(),
            (proposal, stamp) -> proposal.correct(command.key(), command.correction(), stamp, effects.editing()));
      remember(new RememberCorrection(command.teamSpaceId(), command.proposalId().value(),
            command.correction().path().text(), command.correction().value().text(), command.reviewer().name()));
   }

   /**
    * The correction is committed and journaled already: a memory that cannot learn
    * it is logged, never a refusal of the correction.
    */
   private void remember(RememberCorrection correction) {
      try {
         effects.memory().handle(correction);
      } catch (RuntimeException unlearned) {
         LOG.log(System.Logger.Level.WARNING, "The team memory of {0} did not learn a correction: {1}",
               correction.teamSpaceId().value(), unlearned.toString());
      }
   }

   /** What a correction goes through: the example's editing, then the memory. */
   private record CorrectionEffects(ExampleEditing editing, RememberCorrectionHandler memory) {
   }

}
