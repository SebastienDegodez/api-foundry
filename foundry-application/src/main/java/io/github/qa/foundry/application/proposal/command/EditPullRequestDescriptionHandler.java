package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestText;

/**
 * Handles {@link EditPullRequestDescription}: the proposal keeps the person's
 * text, refused once approved (P-I6), and is committed.
 */
public final class EditPullRequestDescriptionHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;

   public EditPullRequestDescriptionHandler(ProposalRepository proposals, UnitOfWork unitOfWork) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
   }

   public void handle(EditPullRequestDescription command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.editPullRequestDescription(new PullRequestText(command.title(), command.body()));
      unitOfWork.commit(proposal);
   }
}
