package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.domain.design.ContractDocument;

/**
 * Handles {@link RetrieveRepositoryContract}: the contract file as the branch
 * holds it (E1.1), or {@link RepositoryContractNotFound}. Reads only.
 */
public final class RetrieveRepositoryContractHandler {
   private final RepositoryContracts repositories;

   public RetrieveRepositoryContractHandler(RepositoryContracts repositories) {
      this.repositories = repositories;
   }

   public ContractDocument handle(RetrieveRepositoryContract query) {
      return repositories.contractAt(query.location())
            .orElseThrow(() -> new RepositoryContractNotFound(query.location()));
   }
}
