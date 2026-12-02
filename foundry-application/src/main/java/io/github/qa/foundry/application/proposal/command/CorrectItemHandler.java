package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ExampleCorrector;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/** Handles {@link CorrectItem}. */
public final class CorrectItemHandler {
   public CorrectItemHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, ExampleCorrector corrector) {
   }

   public void handle(CorrectItem command) {
      // DISTILL stub: the correction is not taken yet.
   }
}
