package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import java.util.List;
import java.util.Optional;

/** Read model of a proposal under review (event model, slice P4). */
public record ProposalReview(ProposalId proposalId, ProposalSubject subject, List<ProposedFile> files, List<Item> items,
      int pendingCount, boolean approved) {

   /**
    * One review item: its key, the technique that produced it, its decision, its
    * values with their origins, what its producer reports about them and the
    * scenario it comes from, if any (E1.3).
    */
   public record Item(ReviewItemKey key, String technique, Decision decision, List<ValueProvenance> values,
         List<ItemNote> notes, Optional<ScenarioProvenance> scenario) {
   }
}
