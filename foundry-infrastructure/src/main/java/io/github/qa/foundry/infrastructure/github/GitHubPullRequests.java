package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeRulesRefused;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestBranchExists;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.TeamFolderOutdated;
import io.github.qa.foundry.domain.proposal.BaseFile;
import io.github.qa.foundry.domain.proposal.BlobId;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.Forge;
import java.net.URI;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * Opens a pull request on GitHub as the GitHub App (E1.5): the Anti-Corruption
 * Layer between a {@link PullRequestDelivery} and the Git Data API. A
 * repository of another forge is not reached. The installation's permissions
 * are read first: without {@code contents:write} or
 * {@code pull_requests:write}, no token is asked for and nothing is written
 * ({@link ForgePermissionMissing}). Then, with a token limited to those two
 * permissions: the head of the base branch and its tree; for a team folder
 * change, the file as the base holds it, walked tree by tree, which must be the
 * one the change was computed from, else nothing is written
 * ({@link TeamFolderOutdated}); one tree holding every file with its content,
 * one commit whose message is the pull request title, the branch, and the pull
 * request with the frozen title and body. A pull request GitHub does not open
 * has its branch deleted, so nothing is left behind.
 */
final class GitHubPullRequests implements PullRequestForge {
   private static final List<String> WRITES = List.of("contents", "pull_requests");
   private static final String CONTENTS_WRITE = "contents:write";
   private static final String PULL_REQUESTS_WRITE = "pull_requests:write";
   private static final String SHA = "sha";
   /**
    * The blob a base holds at a path where it holds no file: the empty text's, so
    * that a file a team folder change creates (E4.2) is expected absent, and a
    * file created there since is never overwritten.
    */
   private static final String ABSENT = BlobId.of("").value();

   private final GitHubApp app;

   GitHubPullRequests(GitHubApp app) {
      this.app = app;
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      try {
         if (delivery.base().repository().forge() != Forge.GITHUB) {
            throw new ForgeRepositoryNotFound(delivery.base());
         }
         Installation installation = app.installationOn(delivery.base().repository())
               .orElseThrow(() -> new ForgeRepositoryNotFound(delivery.base()));
         installation.missingWrite(WRITES).ifPresent(missing -> {
            throw new ForgePermissionMissing(missing);
         });
         InstallationToken token = app.tokenFor(installation, delivery.base().repository(),
               GitHubApp.WRITE_PULL_REQUEST);
         return new Writes(app.api(), token, delivery).open();
      } catch (GitHubUnreachable unreachable) {
         throw new ForgeUnavailable(Forge.GITHUB, unreachable);
      }
   }

   /** The writes of one delivery, in order, on one repository. */
   private record Writes(GitHubApi api, InstallationToken token, PullRequestDelivery delivery) {
      OpenedPullRequest open() {
         String base = baseCommit();
         String baseTree = baseTree(base);
         delivery.expected().forEach(file -> expect(baseTree, file));
         String commit = commit(tree(baseTree), base);
         branch(commit);
         try {
            JsonNode pullRequest = write("/pulls", pullRequest(), PULL_REQUESTS_WRITE);
            return new OpenedPullRequest(URI.create(pullRequest.path("html_url").asText()), delivery.branch(),
                  pin(pullRequest.path("number").asText(), commit));
         } catch (RuntimeException notOpened) {
            deleteBranch();
            throw notOpened;
         }
      }

      /**
       * The number GitHub gave the pull request and the commit Foundry pushed, when
       * GitHub named both (E4.3).
       */
      private static Optional<PullRequestPin> pin(String number, String commit) {
         return Optional.of(number).filter(given -> !given.isBlank()).filter(given -> !commit.isBlank())
               .map(given -> new PullRequestPin(given, new MergeCommit(commit)));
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

      /**
       * Refuses, before any write, a base whose tree does not hold this file with
       * this content: the change was computed from a copy the base has moved away
       * from.
       */
      private void expect(String baseTree, BaseFile file) {
         Optional<String> blob = Optional.of(baseTree);
         for (String name : file.path().split("/")) {
            blob = blob.flatMap(tree -> entry(tree, name));
         }
         if (!blob.orElse(ABSENT).equals(file.blob().value())) {
            throw new TeamFolderOutdated(delivery.base(), file.path());
         }
      }

      /** The object named so in this tree; none when it holds no such name. */
      private Optional<String> entry(String tree, String name) {
         JsonNode entries = GitHubApp.succeeded(api.get(repository() + "/git/trees/" + tree, token.value()))
               .path("tree");
         return StreamSupport.stream(entries.spliterator(), false)
               .filter(entry -> name.equals(entry.path("path").asText())).map(entry -> entry.path(SHA).asText())
               .findFirst();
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

      /**
       * Creates the branch; GitHub answers 422 both for a branch that exists already
       * and for one the repository's rules refuse, told apart by its message.
       */
      private void branch(String commit) {
         GitHubAnswer created = api.post(repository() + "/git/refs", token.value(), GitHubApi.JSON.createObjectNode()
               .put("ref", "refs/heads/" + delivery.branch().value()).put(SHA, commit));
         String message = created.body().path("message").asText().toLowerCase(Locale.ROOT);
         if (created.is(422) && message.contains("already exists")) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         if (created.is(422) && message.contains("rule")) {
            throw new ForgeRulesRefused(delivery.branch());
         }
         refusedWrite(created, CONTENTS_WRITE);
      }

      /** Best effort: the refusal of the pull request is what the person is told. */
      private void deleteBranch() {
         try {
            api.delete(repository() + "/git/refs/heads/" + delivery.branch().value(), token.value());
         } catch (GitHubUnreachable ignored) {
            // The branch stays; the refusal of the pull request is still told.
         }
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
