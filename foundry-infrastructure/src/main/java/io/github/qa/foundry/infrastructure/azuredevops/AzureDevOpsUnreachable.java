package io.github.qa.foundry.infrastructure.azuredevops;

/**
 * Azure DevOps did not answer within the timeout, answered what Foundry cannot
 * read, or Foundry's token file can no longer be read; each gateway turns it
 * into its own refusal. Never carries the token.
 */
final class AzureDevOpsUnreachable extends RuntimeException {
   AzureDevOpsUnreachable(String reason) {
      super(reason);
   }

   AzureDevOpsUnreachable(Throwable cause) {
      super(cause.getClass().getSimpleName(), cause);
   }
}
