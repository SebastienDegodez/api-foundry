package io.github.qa.foundry.application.feature.githubrepositories;

import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory double of the gateway to the git repositories: the files a scenario
 * put on a branch. The GitHub adapter is proven against GitHub simulated by
 * Microcks in a container by the foundry-app integration tests (§11 Tests).
 */
final class InMemoryRepositoryContracts implements RepositoryContracts {
   private final Map<ContractLocation, ContractDocument> files = new HashMap<>();

   void put(ContractLocation location, ContractDocument contract) {
      files.put(location, contract);
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      return Optional.ofNullable(files.get(location));
   }
}
