package io.github.qa.foundry.domain.proposal;

/** Refusal of a pull request body over GitHub's limit. */
public final class PullRequestBodyTooLong extends RuntimeException {
   private final int limit;

   public PullRequestBodyTooLong(int limit) {
      super("PullRequestBodyTooLong");
      this.limit = limit;
   }

   /** The longest body accepted, in characters. */
   public int limit() {
      return limit;
   }
}
