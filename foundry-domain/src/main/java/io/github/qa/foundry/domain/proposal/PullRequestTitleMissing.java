package io.github.qa.foundry.domain.proposal;

/** Refusal of a pull request description without title (E1.10). */
public final class PullRequestTitleMissing extends RuntimeException {
   public PullRequestTitleMissing() {
      super("PullRequestTitleMissing");
   }
}
