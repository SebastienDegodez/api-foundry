package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.Provenance;
import io.github.qa.foundry.domain.proposal.ReviewItem;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.ApiIdentity;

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
            new ProposalSubject(ApiIdentity.of(command.apiName(), command.apiVersion()),
                  new FileStem(command.fileStem())),
            new ProposedFiles(
                  command.files().stream().map(file -> new ProposedFile(file.path(), file.content())).toList()));
      unitOfWork.commit(Proposal.submit(new ProposalId(command.proposalId()), command.teamSpaceId(), content,
            command.items().stream().map(SubmitProposalHandler::pending).toList()));
   }

   private static ReviewItem pending(ReviewItemDraft draft) {
      return ReviewItem.pending(new ReviewItemKey(draft.operation(), new ItemName(draft.itemName())),
            new Provenance(draft.technique(),
                  draft.values().stream().map(value -> new ValueProvenance(value.path(), value.value(), value.origin()))
                        .toList(),
                  draft.notes().stream().map(note -> new ItemNote(note.path(), note.reason())).toList(),
                  draft.scenario().map(scenario -> new ScenarioProvenance(scenario.reference(), scenario.link()))));
   }
}
