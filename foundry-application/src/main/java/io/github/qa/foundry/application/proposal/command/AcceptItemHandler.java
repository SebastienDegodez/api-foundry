package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/** Handles {@link AcceptItem}: the proposal accepts the item and is saved. */
public final class AcceptItemHandler {
   private final ProposalRepository proposals;

   public AcceptItemHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public void handle(AcceptItem command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      proposal.accept(command.item());
      proposals.save(proposal);
   }
}
