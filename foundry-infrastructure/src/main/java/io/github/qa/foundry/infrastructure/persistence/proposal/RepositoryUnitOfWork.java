package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Commits a changed proposal by saving it through the proposal repository: the
 * in-memory store of story #23 has no transaction to open or roll back.
 */
public final class RepositoryUnitOfWork implements UnitOfWork {
   private final ProposalRepository proposals;

   public RepositoryUnitOfWork(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   @Override
   public void commit(Proposal proposal) {
      proposals.save(proposal);
   }
}
