package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link RetrieveProposal}: the proposal of the team space as a
 * {@link ProposalReview}, or {@link ProposalNotFound}.
 */
public final class RetrieveProposalHandler {
   private final ProposalRepository proposals;

   public RetrieveProposalHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public ProposalReview handle(RetrieveProposal query) {
      ProposalReviewBuilder review = new ProposalReviewBuilder();
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).describeTo(review);
      return review.build();
   }
}
