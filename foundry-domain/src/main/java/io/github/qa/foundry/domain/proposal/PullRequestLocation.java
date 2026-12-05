package io.github.qa.foundry.domain.proposal;

import java.net.URI;

/**
 * Where a pull request Foundry opened lives on its forge (E1.5, E4.3): its
 * branches, the base it goes onto and the head Foundry created, and its handle:
 * its address, its number and the commit Foundry pushed.
 */
public record PullRequestLocation(PullRequestBranches branches, PullRequestHandle handle) {
   public PullRequestLocation(PullRequestBranches branches, URI address, PullRequestPin pin) {
      this(branches, new PullRequestHandle(address, pin));
   }

   public URI address() {
      return handle.address();
   }

   public PullRequestPin pin() {
      return handle.pin();
   }
}
