package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.SourceContract;
import java.util.Optional;

/** Handles {@link RetrieveSourceContract}. */
public final class RetrieveSourceContractHandler {
   private final ProposalRepository proposals;

   public RetrieveSourceContractHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public Optional<SourceContract> handle(RetrieveSourceContract query) {
      return Optional.empty();
   }
}
