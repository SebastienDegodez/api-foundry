package io.github.qa.foundry.application.feature.azuredevopsrepositories;

import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory double of the gateway to the Azure DevOps repositories: the files a
 * scenario put on a branch. The Azure DevOps adapter is proven against Azure
 * DevOps simulated by Microcks in a container by the foundry-app integration
 * tests (§11 Tests).
 */
final class InMemoryAzureDevOpsContracts implements RepositoryContracts {
   private final Map<ContractLocation, ContractDocument> files = new HashMap<>();
   private int reads;

   void put(ContractLocation location, ContractDocument contract) {
      files.put(location, contract);
   }

   /** How many reads the repositories received. */
   int reads() {
      return reads;
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      reads++;
      return Optional.ofNullable(files.get(location));
   }
}
