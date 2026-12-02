package io.github.qa.foundry.app.proposal;

/**
 * Refusal of an edit of a pull request description whose request carries no
 * text at all (E1.10).
 */
public final class PullRequestTextMissing extends RuntimeException {
   public PullRequestTextMissing() {
      super("PullRequestTextMissing");
   }
}
