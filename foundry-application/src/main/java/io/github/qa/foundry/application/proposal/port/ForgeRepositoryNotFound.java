package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * Refusal: Foundry's identity on the forge does not reach the repository, or
 * the repository has no such base branch; nothing was written.
 */
public final class ForgeRepositoryNotFound extends RuntimeException {
   private final transient RepositoryBranch base;

   public ForgeRepositoryNotFound(RepositoryBranch base) {
      super("ForgeRepositoryNotFound");
      this.base = base;
   }

   public RepositoryBranch base() {
      return base;
   }
}
