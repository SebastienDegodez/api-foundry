package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.time.Clock;
import java.util.Optional;

/**
 * Foundry as a GitHub App on a repository: it finds the App's installation on
 * the repository and the permissions granted to it
 * ({@code GET /repos/{owner}/{repo}/installation}, as the App), then takes an
 * installation token limited to that repository and to the permissions one
 * exchange needs, least privilege
 * ({@code POST /app/installations/{id}/access_tokens}). A short-lived token per
 * request: none is kept.
 */
final class GitHubApp {
   /** What reading a contract needs: {@code contents: read}. */
   static final ObjectNode READ_CONTENTS = GitHubApi.JSON.createObjectNode().put("contents", "read");
   /**
    * What opening a pull request needs: {@code contents: write},
    * {@code pull_requests: write}.
    */
   static final ObjectNode WRITE_PULL_REQUEST = GitHubApi.JSON.createObjectNode().put("contents", "write")
         .put("pull_requests", "write");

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
    * The App's installation on this repository; none when the App is not installed
    * on it (GitHub answers 404).
    *
    * @throws GitHubUnreachable
    *            when GitHub answers anything else than a success
    */
   Optional<Installation> installationOn(RepositoryName repository) {
      GitHubAnswer installation = api.get("/repos/" + repository.value() + "/installation", appToken());
      if (installation.is(404)) {
         return Optional.empty();
      }
      JsonNode found = succeeded(installation);
      return Optional.of(new Installation(found.path("id").asLong(), found.path("permissions")));
   }

   /**
    * A token of this installation, limited to this repository and to these
    * permissions.
    */
   InstallationToken tokenFor(Installation installation, RepositoryName repository, ObjectNode permissions) {
      ObjectNode request = GitHubApi.JSON.createObjectNode();
      request.putArray("repositories").add(name(repository));
      request.set("permissions", permissions.deepCopy());
      return new InstallationToken(
            succeeded(api.post("/app/installations/" + installation.id() + "/access_tokens", appToken(), request))
                  .path("token").asText());
   }

   /** The body of a successful answer; any other is {@link GitHubUnreachable}. */
   static JsonNode succeeded(GitHubAnswer answer) {
      if (!answer.succeeded()) {
         throw new GitHubUnreachable("GitHub answered " + answer.status());
      }
      return answer.body();
   }

   private String appToken() {
      return key.token(clock.instant());
   }

   private static String name(RepositoryName repository) {
      String value = repository.value();
      return value.substring(value.lastIndexOf('/') + 1);
   }
}
