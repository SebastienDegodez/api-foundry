package io.github.qa.foundry.domain.shared;

/**
 * A branch of a git repository (E1.1, E1.5). Shared kernel: Test design reads a
 * contract on one, Proposal and decision opens a pull request onto one.
 */
public record RepositoryBranch(RepositoryName repository, BranchName branch) {
   public static RepositoryBranch of(Forge forge, String repository, String branch) {
      return new RepositoryBranch(new RepositoryName(forge, repository), new BranchName(branch));
   }
}
