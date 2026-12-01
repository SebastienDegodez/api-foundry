package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.util.List;

/** Read model of a proposal under review (event model, slice P4). */
public record ProposalReview(ProposalId proposalId, ProposalSubject subject, List<ProposedFile> files, List<Item> items,
      int pendingCount, boolean approved) {

   /**
    * One review item: its key, the technique that produced it and its decision.
    */
   public record Item(ReviewItemKey item, String technique, Decision decision) {
   }
}
