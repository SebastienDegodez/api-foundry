package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.Proposal;

/**
 * Persists the one proposal a command changed, in one transaction
 * (CONTRIBUTING.md § Where code belongs, row « Command and handler »).
 */
@FunctionalInterface
public interface UnitOfWork {
   void commit(Proposal proposal);
}
