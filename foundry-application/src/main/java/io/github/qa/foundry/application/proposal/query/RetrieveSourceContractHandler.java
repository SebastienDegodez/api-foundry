package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalDescription;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.SourceContract;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicReference;

/**
 * Handles {@link RetrieveSourceContract}: the contract the proposal tells it is
 * designed from, none when its producer gave none; or {@link ProposalNotFound}.
 * Nothing is stored, no event is raised.
 */
public final class RetrieveSourceContractHandler {
   private final ProposalRepository proposals;

   public RetrieveSourceContractHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public Optional<SourceContract> handle(RetrieveSourceContract query) {
      AtomicReference<SourceContract> told = new AtomicReference<>();
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).describeTo(new ProposalDescription() {
               @Override
               public void contract(SourceContract contract) {
                  told.set(contract);
               }
            });
      return Optional.ofNullable(told.get());
   }
}
