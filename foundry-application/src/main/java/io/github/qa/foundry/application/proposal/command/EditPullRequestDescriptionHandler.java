package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/** Handles {@link EditPullRequestDescription}. */
public final class EditPullRequestDescriptionHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;

   public EditPullRequestDescriptionHandler(ProposalRepository proposals, UnitOfWork unitOfWork) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
   }

   public void handle(EditPullRequestDescription command) {
      // Skeleton: DELIVER keeps the edited text.
   }
}
