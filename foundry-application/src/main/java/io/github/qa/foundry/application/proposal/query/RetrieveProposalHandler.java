package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ReviewItem;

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
      Proposal proposal = proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId()));
      return new ProposalReview(proposal.id(), proposal.content().subject(), proposal.content().files(),
            proposal.items().map(RetrieveProposalHandler::item).toList(), proposal.pendingCount(),
            proposal.isApproved());
   }

   private static ProposalReview.Item item(ReviewItem item) {
      return new ProposalReview.Item(item.key(), item.provenance().technique(), item.decision());
   }
}
