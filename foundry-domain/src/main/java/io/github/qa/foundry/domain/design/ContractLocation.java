package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * Where a contract file lives in a git repository: a branch of a repository on
 * its forge, and a path (E1.1).
 */
public record ContractLocation(RepositoryBranch branch, ContractPath path) {
   public static ContractLocation of(Forge forge, String repository, String branch, String path) {
      return new ContractLocation(RepositoryBranch.of(forge, repository, branch), new ContractPath(path));
   }
}
