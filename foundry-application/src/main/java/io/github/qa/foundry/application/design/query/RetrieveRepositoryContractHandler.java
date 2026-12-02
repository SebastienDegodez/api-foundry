package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.design.ContractDocument;

/**
 * Handles {@link RetrieveRepositoryContract}: the contract file as the branch
 * holds it (E1.1), or {@link RepositoryContractNotFound}. Reads only. A
 * repository the team space's settings do not allow is refused before the forge
 * is asked, with the same refusal as an absent file, so the answer never tells
 * whether another team's repository exists (§11 Isolation).
 */
public final class RetrieveRepositoryContractHandler {
   private final RepositoryContracts repositories;
   private final RepositoryAccess access;

   public RetrieveRepositoryContractHandler(RepositoryContracts repositories, RepositoryAccess access) {
      this.repositories = repositories;
      this.access = access;
   }

   public ContractDocument handle(RetrieveRepositoryContract query) {
      if (!access.allows(query.teamSpaceId(), query.location().branch().repository())) {
         throw new RepositoryContractNotFound(query.location());
      }
      return repositories.contractAt(query.location())
            .orElseThrow(() -> new RepositoryContractNotFound(query.location()));
   }
}
