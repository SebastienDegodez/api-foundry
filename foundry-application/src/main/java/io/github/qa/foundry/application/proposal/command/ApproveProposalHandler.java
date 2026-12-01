package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ApproveProposal}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class ApproveProposalHandler {
   private final ProposalRepository proposals;

   public ApproveProposalHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public void handle(ApproveProposal command) {
   }
}
