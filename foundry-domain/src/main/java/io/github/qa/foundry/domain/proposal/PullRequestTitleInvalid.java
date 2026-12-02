package io.github.qa.foundry.domain.proposal;

/** Refusal of a pull request title over GitHub's limit or on several lines. */
public final class PullRequestTitleInvalid extends RuntimeException {
   private final int limit;

   public PullRequestTitleInvalid(int limit) {
      super("PullRequestTitleInvalid");
      this.limit = limit;
   }

   /** The longest title accepted, in characters. */
   public int limit() {
      return limit;
   }
}
