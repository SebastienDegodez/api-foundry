package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;

/**
 * Handles {@link SubmitProposal}: maps the published records to a new
 * {@link Proposal} whose items all await a decision, and commits it.
 */
public final class SubmitProposalHandler {
   private final UnitOfWork unitOfWork;

   public SubmitProposalHandler(UnitOfWork unitOfWork) {
      this.unitOfWork = unitOfWork;
   }

   public void handle(SubmitProposal command) {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(command.apiName(), command.apiVersion(), command.fileStem()),
            command.files().stream().map(file -> new ProposedFile(file.path(), file.content())).toList());
      unitOfWork.commit(Proposal.submit(new ProposalId(command.proposalId()), command.teamSpaceId(), content,
            command.items().stream().map(SubmitProposalHandler::pending).toList()));
   }

   private static ReviewItem pending(ReviewItemDraft draft) {
      return ReviewItem.pending(new ReviewItemKey(draft.operation(), draft.itemName()),
            new Provenance(draft.technique()));
   }
}
