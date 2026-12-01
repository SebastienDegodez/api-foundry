package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link SubmitProposal}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class SubmitProposalHandler {
   private final ProposalRepository proposals;

   public SubmitProposalHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public void handle(SubmitProposal command) {
   }
}
