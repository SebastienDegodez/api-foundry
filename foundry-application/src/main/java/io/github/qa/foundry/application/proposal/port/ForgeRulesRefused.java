package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.BranchName;

/**
 * Refusal: the repository's rules (a ruleset, a branch protection or a branch
 * policy) refuse the branch of the pull request; nothing is left in the
 * repository. Carries the branch.
 */
public final class ForgeRulesRefused extends RuntimeException {
   private final transient BranchName branch;

   public ForgeRulesRefused(BranchName branch) {
      super("ForgeRulesRefused");
      this.branch = branch;
   }

   public BranchName branch() {
      return branch;
   }
}
