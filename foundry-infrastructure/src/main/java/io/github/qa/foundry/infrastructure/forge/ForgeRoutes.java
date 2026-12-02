package io.github.qa.foundry.infrastructure.forge;

import io.github.qa.foundry.application.design.port.RepositoryContractFiles;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.port.RepositoryUnavailable;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Map;
import java.util.Optional;

/**
 * The gateways to git repositories, one per forge, behind the forge-neutral
 * ports (E1.1, E1.5): a contract is read, and a pull request opened, by the
 * gateway of its repository's forge ({@code github}, {@code azure-devops}). A
 * forge without a gateway is unavailable, the others stay usable.
 */
public final class ForgeRoutes implements RepositoryContracts, RepositoryContractFiles, PullRequestForge {
   private final Map<Forge, RepositoryContracts> contracts;
   private final Map<Forge, PullRequestForge> pullRequests;
   private final Map<Forge, RepositoryContractFiles> files;

   public ForgeRoutes(Map<Forge, RepositoryContracts> contracts, Map<Forge, PullRequestForge> pullRequests) {
      this(contracts, pullRequests, Map.of());
   }

   /** With the gateways that list a branch's files, by forge (E5.6). */
   public ForgeRoutes(Map<Forge, RepositoryContracts> contracts, Map<Forge, PullRequestForge> pullRequests,
         Map<Forge, RepositoryContractFiles> files) {
      this.contracts = Map.copyOf(contracts);
      this.pullRequests = Map.copyOf(pullRequests);
      this.files = Map.copyOf(files);
   }

   @Override
   public Optional<RepositoryFiles> filesOn(RepositoryBranch branch) {
      Forge forge = branch.repository().forge();
      return Optional.ofNullable(files.get(forge)).orElseThrow(() -> new RepositoryUnavailable(forge)).filesOn(branch);
   }

   @Override
   public Optional<ContractDocument> contractAt(ContractLocation location) {
      Forge forge = location.branch().repository().forge();
      return Optional.ofNullable(contracts.get(forge)).orElseThrow(() -> new RepositoryUnavailable(forge))
            .contractAt(location);
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      Forge forge = delivery.base().repository().forge();
      return Optional.ofNullable(pullRequests.get(forge)).orElseThrow(() -> new ForgeUnavailable(forge)).open(delivery);
   }
}
