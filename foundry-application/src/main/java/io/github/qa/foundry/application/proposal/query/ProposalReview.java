package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ConfidenceScore;
import io.github.qa.foundry.domain.proposal.CoverageGap;
import io.github.qa.foundry.domain.proposal.Decision;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.RepresentedCalls;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;

/**
 * Read model of a proposal under review (event model, slice P4): its files, its
 * items, what the submission could not cover, the notices of its producer and
 * its notes on the proposal as a whole, and the confidence threshold of the
 * team space its items' scores are held against and whether the team allows
 * automatic acceptance above it (E4.3).
 */
public record ProposalReview(ProposalId proposalId, ProposalSubject subject, List<ProposedFile> files, List<Item> items,
      List<CoverageGap> uncovered, int pendingCount, boolean approved, List<Notice> notices, List<ProposalNote> notes,
      BigDecimal threshold, boolean thresholdInvalid, boolean automaticAcceptance) {

   /**
    * One review item: its key, the technique and versioned algorithm that produced
    * it, its decision, its values with their origins and what its producer reports
    * about them, the scenario it comes from, if any (E1.3), and the observed calls
    * it stands for, if any (E2.16), its confidence score from the origins of its
    * values and whether that score is below the team's threshold (E4.3, E4.6).
    */
   public record Item(ReviewItemKey key, String technique, Optional<AlgorithmRef> algorithm, Decision decision,
         List<ValueProvenance> values, List<ItemNote> notes, Optional<ScenarioProvenance> scenario,
         Optional<RepresentedCalls> representedCalls, ConfidenceScore confidence, boolean belowThreshold) {
   }

   /**
    * What the producer of the proposal reports about one operation, as a reason
    * ({@code NoDeclaredErrorResponse}).
    */
   public record Notice(OperationKey operation, String reason) {
   }
}
