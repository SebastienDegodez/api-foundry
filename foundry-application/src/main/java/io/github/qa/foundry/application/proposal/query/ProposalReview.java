package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * Read model of a proposal under review (event model, slice P4): its files, its
 * items and what the submission could not cover.
 */
public record ProposalReview(ProposalId proposalId, ProposalSubject subject, List<ProposedFile> files, List<Item> items,
      List<CoverageGap> uncovered, int pendingCount, boolean approved) {

   /**
    * One review item: its key, the technique and versioned algorithm that produced
    * it and its decision.
    */
   public record Item(ReviewItemKey key, String technique, Optional<AlgorithmRef> algorithm, Decision decision) {
   }
}
