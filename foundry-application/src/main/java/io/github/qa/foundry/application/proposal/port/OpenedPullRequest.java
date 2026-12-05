package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.PullRequestPin;
import io.github.qa.foundry.domain.shared.BranchName;
import java.net.URI;
import java.util.Optional;

/**
 * Read model: the pull request a forge opened, its address and its branch, and,
 * when the forge named them, its number and the commit Foundry pushed (E4.3).
 */
public record OpenedPullRequest(URI address, BranchName branch, Optional<PullRequestPin> pin) {
   /** A pull request whose number and pushed commit are not known. */
   public OpenedPullRequest(URI address, BranchName branch) {
      this(address, branch, Optional.empty());
   }
}
