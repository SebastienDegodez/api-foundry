package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ConfidenceThresholds;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link RetrieveProposal}: the proposal of the team space as a
 * {@link ProposalReview}, its items scored and held against the team space's
 * confidence threshold (E4.3, E4.6), or {@link ProposalNotFound}: the proposal
 * is found before the threshold is read, so an unknown one is never mistaken
 * for anything else.
 */
public final class RetrieveProposalHandler {
   private final ProposalRepository proposals;
   private final ConfidenceThresholds thresholds;

   public RetrieveProposalHandler(ProposalRepository proposals, ConfidenceThresholds thresholds) {
      this.proposals = proposals;
      this.thresholds = thresholds;
   }

   /**
    * A handler for a reader that does not hold the scores against a team's own
    * threshold: every team space has the default one, 0.80.
    */
   public RetrieveProposalHandler(ProposalRepository proposals) {
      this(proposals, ConfidenceThresholds.UNSET);
   }

   public ProposalReview handle(RetrieveProposal query) {
      Proposal proposal = proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId()));
      ProposalReviewBuilder review = new ProposalReviewBuilder(thresholds.of(query.teamSpaceId()));
      proposal.describeTo(review);
      return review.build();
   }
}
