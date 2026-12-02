package io.github.qa.foundry.infrastructure.github;

import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import java.net.URI;
import java.time.Clock;
import java.time.Duration;

/**
 * Foundry's access to GitHub, built once when it starts: as one GitHub App at
 * an explicit API URL, or none. It hands out the gateway that reads contracts
 * (Test design) and the one that opens pull requests (Proposal and decision). A
 * bad configuration (an API URL that is not HTTPS, a key file without an RSA
 * key) is refused here, so Foundry does not start with it.
 */
public final class GitHubAccess {
   private final RepositoryContracts contracts;
   private final PullRequestForge pullRequests;

   private GitHubAccess(RepositoryContracts contracts, PullRequestForge pullRequests) {
      this.contracts = contracts;
      this.pullRequests = pullRequests;
   }

   /** No GitHub App: every read and every pull request is unavailable. */
   public static GitHubAccess none() {
      NoGitHub none = new NoGitHub();
      return new GitHubAccess(none, none);
   }

   /**
    * The GitHub App of this key, at this API URL ({@code https://api.github.com}),
    * every exchange bounded by the timeout.
    */
   public static GitHubAccess of(URI api, Duration timeout, GitHubAppKey key) {
      GitHubApp app = new GitHubApp(new GitHubApi(api, timeout), key, Clock.systemUTC());
      return new GitHubAccess(new GitHubContracts(app), new GitHubPullRequests(app));
   }

   public RepositoryContracts contracts() {
      return contracts;
   }

   public PullRequestForge pullRequests() {
      return pullRequests;
   }
}
