package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestBranchExists;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import java.net.URI;
import java.util.List;

/**
 * Opens a pull request on GitHub as the GitHub App (E1.5): the Anti-Corruption
 * Layer between a {@link PullRequestDelivery} and the Git Data API. The
 * installation token's permissions are read first: without
 * {@code contents:write} or {@code pull_requests:write}, nothing is written
 * ({@link ForgePermissionMissing}). Then the head of the base branch and its
 * tree, one tree holding every file with its content, one commit whose message
 * is the pull request title, the branch, and the pull request with the frozen
 * title and body.
 */
final class GitHubPullRequests implements PullRequestForge {
   private static final List<String> WRITES = List.of("contents", "pull_requests");
   private static final String CONTENTS_WRITE = "contents:write";
   private static final String PULL_REQUESTS_WRITE = "pull_requests:write";
   private static final String SHA = "sha";

   private final GitHubApp app;

   GitHubPullRequests(GitHubApp app) {
      this.app = app;
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      try {
         InstallationToken token = app.tokenFor(delivery.base().repository())
               .orElseThrow(() -> new ForgeRepositoryNotFound(delivery.base()));
         token.missingWrite(WRITES).ifPresent(missing -> {
            throw new ForgePermissionMissing(missing);
         });
         return new Writes(app.api(), token, delivery).open();
      } catch (GitHubUnreachable unreachable) {
         throw new ForgeUnavailable(unreachable);
      }
   }

   /** The writes of one delivery, in order, on one repository. */
   private record Writes(GitHubApi api, InstallationToken token, PullRequestDelivery delivery) {
      OpenedPullRequest open() {
         String base = baseCommit();
         String commit = commit(tree(baseTree(base)), base);
         branch(commit);
         JsonNode pullRequest = write("/pulls", pullRequest(), PULL_REQUESTS_WRITE);
         return new OpenedPullRequest(URI.create(pullRequest.path("html_url").asText()), delivery.branch());
      }

      private String baseCommit() {
         GitHubAnswer head = api.get(repository() + "/git/ref/heads/" + delivery.base().branch().value(),
               token.value());
         if (head.is(404)) {
            throw new ForgeRepositoryNotFound(delivery.base());
         }
         return GitHubApp.succeeded(head).path("object").path(SHA).asText();
      }

      private String baseTree(String commit) {
         return GitHubApp.succeeded(api.get(repository() + "/git/commits/" + commit, token.value())).path("tree")
               .path(SHA).asText();
      }

      private String tree(String baseTree) {
         ObjectNode tree = GitHubApi.JSON.createObjectNode().put("base_tree", baseTree);
         ArrayNode files = tree.putArray("tree");
         delivery.files().stream().forEach(file -> files.addObject().put("path", file.path()).put("mode", "100644")
               .put("type", "blob").put("content", file.content()));
         return write("/git/trees", tree, CONTENTS_WRITE).path(SHA).asText();
      }

      private String commit(String tree, String parent) {
         ObjectNode commit = GitHubApi.JSON.createObjectNode().put("message", delivery.description().title().value())
               .put("tree", tree);
         commit.putArray("parents").add(parent);
         return write("/git/commits", commit, CONTENTS_WRITE).path(SHA).asText();
      }

      private void branch(String commit) {
         GitHubAnswer created = api.post(repository() + "/git/refs", token.value(), GitHubApi.JSON.createObjectNode()
               .put("ref", "refs/heads/" + delivery.branch().value()).put(SHA, commit));
         if (created.is(422)) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         refusedWrite(created, CONTENTS_WRITE);
      }

      private ObjectNode pullRequest() {
         return GitHubApi.JSON.createObjectNode().put("title", delivery.description().title().value())
               .put("body", delivery.description().body().value()).put("head", delivery.branch().value())
               .put("base", delivery.base().branch().value());
      }

      private JsonNode write(String path, JsonNode body, String permission) {
         return refusedWrite(api.post(repository() + path, token.value(), body), permission);
      }

      /**
       * The body of an accepted write; a write GitHub forbids (403) names the
       * permission it needs.
       */
      private static JsonNode refusedWrite(GitHubAnswer answer, String permission) {
         if (answer.is(403)) {
            throw new ForgePermissionMissing(permission);
         }
         return GitHubApp.succeeded(answer);
      }

      private String repository() {
         return "/repos/" + delivery.base().repository().value();
      }
   }
}
