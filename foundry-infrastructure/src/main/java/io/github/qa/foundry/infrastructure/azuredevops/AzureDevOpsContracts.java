package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.Optional;

/**
 * Reads a contract file on a branch of an Azure DevOps repository with
 * Foundry's token (E1.1): the Anti-Corruption Layer that turns the Git Items
 * answer
 * ({@code GET /{organization}/{project}/_apis/git/repositories/{repository}/items?path=/{path}&versionDescriptor.version={branch}&includeContent=true})
 * into a source-neutral {@link ContractDocument} named by its path. Reads only:
 * the token needs no more than « Code (Read) ». A repository of another forge,
 * a project or repository the token does not reach, or a branch without that
 * file (404), gives none. Azure DevOps not answering in time, or answering an
 * error, is {@link RepositoryUnavailable}.
 */
final class AzureDevOpsContracts implements RepositoryContracts {
   private final AzureDevOpsApi api;

   AzureDevOpsContracts(AzureDevOpsApi api) {
      this.api = api;
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      try {
         return AzureDevOpsRepository.of(location.branch().repository())
               .flatMap(repository -> read(repository, location));
      } catch (AzureDevOpsUnreachable unreachable) {
         throw new RepositoryUnavailable(Forge.AZURE_DEVOPS, unreachable);
      }
   }

   private Optional<ContractDocument> read(AzureDevOpsRepository repository, ContractLocation location) {
      AzureDevOpsAnswer file = api
            .get(repository.path() + "/items?path=" + AzureDevOpsApi.encoded("/" + location.path().value())
                  + "&versionDescriptor.versionType=branch&versionDescriptor.version="
                  + AzureDevOpsApi.encoded(location.branch().branch().value()) + "&includeContent=true");
      if (file.is(404)) {
         return Optional.empty();
      }
      return Optional.of(file.succeededBody()).map(content -> content.path("content")).filter(JsonNode::isTextual)
            .map(content -> new ContractDocument(location.path().value(), content.asText()));
   }
}
