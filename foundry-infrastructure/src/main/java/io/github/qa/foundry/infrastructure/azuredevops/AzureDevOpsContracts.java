package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Optional;
import java.util.stream.StreamSupport;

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
 * <p>
 * It also lists the files of a branch (E5.6), as GitHub's tree does: the Git
 * Items list
 * ({@code GET .../items?scopePath=/&recursionLevel=Full&versionDescriptor.version={branch}}),
 * only its files (blobs: no folder, no submodule), the leading {@code /} of
 * each path removed, at most {@link #MAXIMUM_ENTRIES} entries read (folders
 * included); more entries mark the listing truncated.
 */
final class AzureDevOpsContracts implements RepositoryContracts, RepositoryContractFiles {
   static final int MAXIMUM_ENTRIES = 10_000;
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

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      try {
         return AzureDevOpsRepository.of(branch.repository()).flatMap(repository -> list(repository, branch));
      } catch (AzureDevOpsUnreachable unreachable) {
         throw new RepositoryUnavailable(Forge.AZURE_DEVOPS, unreachable);
      }
   }

   private Optional<RepositoryFiles> list(AzureDevOpsRepository repository, RepositoryBranch branch) {
      AzureDevOpsAnswer listing = api.get(repository.path()
            + "/items?scopePath=%2F&recursionLevel=Full&versionDescriptor.versionType=branch&versionDescriptor.version="
            + AzureDevOpsApi.encoded(branch.branch().value()));
      if (listing.is(404)) {
         return Optional.empty();
      }
      JsonNode entries = listing.succeededBody().path("value");
      return Optional.of(new RepositoryFiles(
            StreamSupport.stream(entries.spliterator(), false).limit(MAXIMUM_ENTRIES)
                  .filter(entry -> "blob".equals(entry.path("gitObjectType").asText()))
                  .map(entry -> entry.path("path").asText())
                  .map(path -> path.startsWith("/") ? path.substring(1) : path).toList(),
            entries.size() > MAXIMUM_ENTRIES));
   }
}
