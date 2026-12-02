package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * Where a contract file lives in a git repository: a branch and a path (E1.1).
 */
public record ContractLocation(RepositoryBranch branch, ContractPath path) {
   public static ContractLocation of(String repository, String branch, String path) {
      return new ContractLocation(RepositoryBranch.of(repository, branch), new ContractPath(path));
   }
}
