package io.github.qa.foundry.domain.proposal;

/**
 * The title of a pull request, within GitHub's limits (E1.10): not blank
 * ({@link PullRequestTitleMissing}), one line of at most 256 characters
 * ({@link PullRequestTitleInvalid}).
 */
public record PullRequestTitle(String value) {
   public static final int LIMIT = 256;

   public PullRequestTitle {
      if (value == null || value.isBlank()) {
         throw new PullRequestTitleMissing();
      }
      if (value.length() > LIMIT || value.lines().count() > 1) {
         throw new PullRequestTitleInvalid(LIMIT);
      }
   }
}
