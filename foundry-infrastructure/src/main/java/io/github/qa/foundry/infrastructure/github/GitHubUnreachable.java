package io.github.qa.foundry.infrastructure.github;

/**
 * GitHub did not answer within the timeout, or answered what Foundry cannot
 * read; each gateway turns it into its own refusal.
 */
final class GitHubUnreachable extends RuntimeException {
   GitHubUnreachable(String reason) {
      super(reason);
   }

   GitHubUnreachable(Throwable cause) {
      super(cause.getClass().getSimpleName(), cause);
   }
}
