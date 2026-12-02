package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import java.util.List;

/**
 * Read model of a proposal under review (event model, slice P4): its files, its
 * items and the notes on the proposal as a whole.
 */
public record ProposalReview(ProposalId proposalId, ProposalSubject subject, List<ProposedFile> files, List<Item> items,
      List<ProposalNote> notes, int pendingCount, boolean approved) {

   /**
    * One review item: its key, the technique that produced it, its decision, its
    * values with their origins and what its producer reports about them.
    */
   public record Item(ReviewItemKey key, String technique, Decision decision, List<ValueProvenance> values,
         List<ItemNote> notes) {
   }
}
