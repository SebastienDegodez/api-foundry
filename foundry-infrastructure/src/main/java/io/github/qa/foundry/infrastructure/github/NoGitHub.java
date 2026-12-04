package io.github.qa.foundry.infrastructure.github;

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
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Optional;

/**
 * No GitHub App configured ({@code foundry.github-app.id} unset): no repository
 * can be read nor written; the other contract sources and the ZIP do not depend
 * on it.
 */
final class NoGitHub implements RepositoryContracts, RepositoryContractFiles, PullRequestForge, PullRequestMerges {
   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      throw new RepositoryUnavailable(Forge.GITHUB);
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      throw new RepositoryUnavailable(Forge.GITHUB);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      throw new ForgeUnavailable(Forge.GITHUB);
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestBranches pullRequest) {
      throw new ForgeUnavailable(Forge.GITHUB);
   }

   @Override
   public ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus status) {
      throw new ForgeUnavailable(Forge.GITHUB);
   }
}
