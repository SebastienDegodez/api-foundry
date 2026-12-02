package io.github.qa.foundry.infrastructure.azuredevops;

import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import java.net.URI;
import java.time.Duration;

/**
 * Foundry's access to Azure DevOps, built once when it starts: with one token
 * at an explicit URL, or none. It hands out the gateway that reads contracts
 * (Test design) and the one that opens pull requests (Proposal and decision). A
 * bad configuration (a URL that is not HTTPS, a token file without a token, an
 * unknown token kind) is refused here, so Foundry does not start with it.
 */
public final class AzureDevOpsAccess {
   private final RepositoryContracts contracts;
   private final PullRequestForge pullRequests;

   private AzureDevOpsAccess(RepositoryContracts contracts, PullRequestForge pullRequests) {
      this.contracts = contracts;
      this.pullRequests = pullRequests;
   }

   /** No Azure DevOps token: every read and every pull request is unavailable. */
   public static AzureDevOpsAccess none() {
      NoAzureDevOps none = new NoAzureDevOps();
      return new AzureDevOpsAccess(none, none);
   }

   /**
    * Azure DevOps at this URL ({@code https://dev.azure.com}), with this token,
    * every exchange bounded by the timeout.
    */
   public static AzureDevOpsAccess of(URI url, Duration timeout, AzureDevOpsToken token) {
      AzureDevOpsApi api = new AzureDevOpsApi(url, timeout, token);
      return new AzureDevOpsAccess(new AzureDevOpsContracts(api), new AzureDevOpsPullRequests(api));
   }

   public RepositoryContracts contracts() {
      return contracts;
   }

   public PullRequestForge pullRequests() {
      return pullRequests;
   }
}
