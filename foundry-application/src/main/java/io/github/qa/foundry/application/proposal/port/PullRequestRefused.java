package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;

/**
 * Refusal: the forge does not open the pull request for a reason of its own (an
 * active pull request already exists from that branch, or the branch is gone);
 * the branch Foundry created for it is deleted. Carries the forge and the
 * branch.
 */
public final class PullRequestRefused extends RuntimeException {
   private final Forge forge;
   private final transient BranchName branch;

   public PullRequestRefused(Forge forge, BranchName branch) {
      super("PullRequestRefused");
      this.forge = forge;
      this.branch = branch;
   }

   public Forge forge() {
      return forge;
   }

   public BranchName branch() {
      return branch;
   }
}
