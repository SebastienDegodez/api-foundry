package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link RetrieveProposal}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class RetrieveProposalHandler {
   private final ProposalRepository proposals;

   public RetrieveProposalHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public ProposalReview handle(RetrieveProposal query) {
      return null;
   }
}
