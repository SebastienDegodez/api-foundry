package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.time.Clock;
import java.util.Optional;

/**
 * Foundry as a GitHub App on a repository: it finds the App's installation on
 * the repository ({@code GET /repos/{owner}/{repo}/installation}, as the App)
 * and takes an installation token limited to that repository
 * ({@code POST /app/installations/{id}/access_tokens}), with the permissions
 * GitHub grants it. A short-lived token per request: none is kept.
 */
final class GitHubApp {
   private final GitHubApi api;
   private final GitHubAppKey key;
   private final Clock clock;

   GitHubApp(GitHubApi api, GitHubAppKey key, Clock clock) {
      this.api = api;
      this.key = key;
      this.clock = clock;
   }

   GitHubApi api() {
      return api;
   }

   /**
    * The installation token of this repository; none when the App is not installed
    * on it (GitHub answers 404).
    *
    * @throws GitHubUnreachable
    *            when GitHub answers anything else than a success
    */
   Optional<InstallationToken> tokenFor(RepositoryName repository) {
      String appToken = key.token(clock.instant());
      GitHubAnswer installation = api.get("/repos/" + repository.value() + "/installation", appToken);
      if (installation.is(404)) {
         return Optional.empty();
      }
      JsonNode token = succeeded(
            api.post("/app/installations/" + succeeded(installation).path("id").asLong() + "/access_tokens", appToken,
                  GitHubApi.JSON.createObjectNode().set("repositories",
                        GitHubApi.JSON.createArrayNode().add(name(repository)))));
      return Optional.of(new InstallationToken(token.path("token").asText(), token.path("permissions")));
   }

   /** The body of a successful answer; any other is {@link GitHubUnreachable}. */
   static JsonNode succeeded(GitHubAnswer answer) {
      if (!answer.succeeded()) {
         throw new GitHubUnreachable("GitHub answered " + answer.status());
      }
      return answer.body();
   }

   private static String name(RepositoryName repository) {
      String value = repository.value();
      return value.substring(value.lastIndexOf('/') + 1);
   }
}
