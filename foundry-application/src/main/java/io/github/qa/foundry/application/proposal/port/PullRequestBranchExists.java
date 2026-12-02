package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.BranchName;

/**
 * Refusal: the branch of the pull request already exists in the repository (a
 * pull request of this proposal was already opened); no pull request is opened.
 */
public final class PullRequestBranchExists extends RuntimeException {
   private final transient BranchName branch;

   public PullRequestBranchExists(BranchName branch) {
      super("PullRequestBranchExists");
      this.branch = branch;
   }

   public BranchName branch() {
      return branch;
   }
}
