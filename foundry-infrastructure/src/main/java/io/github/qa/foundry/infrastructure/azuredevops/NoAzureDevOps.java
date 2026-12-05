package io.github.qa.foundry.infrastructure.azuredevops;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Optional;

/**
 * No Azure DevOps token configured ({@code foundry.azure-devops.token-path}
 * unset): no Azure DevOps repository can be read nor written; the other forges,
 * contract sources and the ZIP do not depend on it.
 */
final class NoAzureDevOps implements RepositoryContracts, RepositoryContractFiles, PullRequestForge, PullRequestMerges {
   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      throw new RepositoryUnavailable(Forge.AZURE_DEVOPS);
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      throw new RepositoryUnavailable(Forge.AZURE_DEVOPS);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      throw new ForgeUnavailable(Forge.AZURE_DEVOPS);
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestLocation pullRequest) {
      throw new ForgeUnavailable(Forge.AZURE_DEVOPS);
   }

   @Override
   public ForgeMergeResult merge(PullRequestLocation pullRequest) {
      throw new ForgeUnavailable(Forge.AZURE_DEVOPS);
   }
}
