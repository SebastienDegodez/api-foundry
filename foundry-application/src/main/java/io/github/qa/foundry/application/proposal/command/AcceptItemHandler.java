package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link AcceptItem}. Skeleton: behaviour comes with the story's
 * delivery.
 */
public final class AcceptItemHandler {
   private final ProposalRepository proposals;

   public AcceptItemHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public void handle(AcceptItem command) {
   }
}
