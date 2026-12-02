package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * Refusal: the base branch does not hold the file of a team folder change as
 * Foundry read it, another content or none (E5.3). The pull request would
 * revert the lines merged since, so nothing is written; names the file and the
 * base.
 */
public final class TeamFolderOutdated extends RuntimeException {
   private final transient RepositoryBranch base;
   private final String path;

   public TeamFolderOutdated(RepositoryBranch base, String path) {
      super("TeamFolderOutdated");
      this.base = base;
      this.path = path;
   }

   public RepositoryBranch base() {
      return base;
   }

   /** The repository path of the file. */
   public String path() {
      return path;
   }
}
