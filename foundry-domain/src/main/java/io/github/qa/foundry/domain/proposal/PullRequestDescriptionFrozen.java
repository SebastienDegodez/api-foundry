package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of an edit of the pull request description once the proposal is
 * approved (P-I6): the approved snapshot holds the description as reviewed.
 */
public final class PullRequestDescriptionFrozen extends RuntimeException {
   public PullRequestDescriptionFrozen() {
      super("PullRequestDescriptionFrozen");
   }
}
