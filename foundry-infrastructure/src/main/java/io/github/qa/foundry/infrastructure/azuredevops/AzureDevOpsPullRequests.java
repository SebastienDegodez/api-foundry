package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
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
import io.github.qa.foundry.application.proposal.port.PullRequestRefused;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestBodyTooLong;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.StreamSupport;

/**
 * Opens a pull request on Azure DevOps with Foundry's token (E1.5): the
 * Anti-Corruption Layer between a {@link PullRequestDelivery} and the Azure
 * DevOps REST API. A repository of another forge is not reached. A description
 * longer than Azure DevOps keeps (4,000 characters) is refused before anything
 * is sent ({@link PullRequestBodyTooLong}): the reviewed text is never cut.
 * Then the repository is found (its id, its project's id and its web address);
 * a token Azure DevOps refuses there (401, 403, or its sign-in page, 203) is
 * the missing right « Code (Read &amp; Write) ». Azure DevOps then evaluates,
 * for Foundry's identity on it, the rights « Create branch » and « Contribute
 * to pull requests »: one missing is that right too, and nothing is written
 * ({@link ForgePermissionMissing}); a token that may not ask (outside its
 * scopes) leaves the question to the writes themselves, each refused for the
 * same right. Then the head of the base branch is read; for a team folder
 * change, the file at the base commit must be the one the change was computed
 * from, else nothing is written ({@link TeamFolderOutdated}); and the
 * proposal's branch must not exist. The branch is created at the base commit,
 * only if no one holds that name (create only, never forced); one push then
 * moves it from the base commit to one commit of every file (added, or edited
 * when the base holds it) whose message is the pull request title; then the
 * pull request with the frozen title and description. A push or a pull request
 * Azure DevOps refuses has the branch Foundry created deleted, from the commit
 * Foundry left it at only: a branch moved by someone else is left, and a
 * deletion Azure DevOps refuses is logged, without the token.
 */
final class AzureDevOpsPullRequests implements PullRequestForge {
   /** The longest description Azure DevOps keeps. */
   static final int DESCRIPTION_LIMIT = 4_000;
   /**
    * The right a token needs to push and open pull requests, as Azure DevOps names
    * it.
    */
   static final String CODE_WRITE = "Code (Read & Write)";
   /** The security namespace of Git repositories. */
   private static final String GIT_REPOSITORIES = "2e9eb7ed-3c0a-47d4-87c1-0ffdd275fd87";
   /** « Create branch », « Contribute to pull requests ». */
   private static final List<Integer> WRITE_RIGHTS = List.of(16, 16384);
   private static final String NO_COMMIT = "0000000000000000000000000000000000000000";
   private static final String HEADS = "refs/heads/";
   /**
    * The blob a base holds at a path where it holds no file: the empty text's, so
    * that a file a team folder change creates (E4.2) is expected absent, and a
    * file created there since is never overwritten.
    */
   private static final String ABSENT = BlobId.of("").value();
   /** A branch someone holds already: the creation found it there. */
   private static final Set<String> HELD = Set.of("staleOldObjectId", "refNameConflict");
   /** A branch Foundry's identity may not create. */
   private static final Set<String> NOT_ALLOWED = Set.of("createBranchPermissionRequired", "writePermissionRequired");
   /** A branch the repository's policies refuse. */
   private static final Set<String> RULED_OUT = Set.of("rejectedByPolicy", "rejectedByPlugin", "locked");
   /**
    * A pull request Azure DevOps does not open for a reason of its own: an active
    * one exists from that branch already, or the branch is gone.
    */
   private static final List<String> PULL_REQUEST_REFUSALS = List.of("TF401179", "TF401398");
   private static final System.Logger LOG = System.getLogger(AzureDevOpsPullRequests.class.getName());

   private final AzureDevOpsApi api;

   AzureDevOpsPullRequests(AzureDevOpsApi api) {
      this.api = api;
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      AzureDevOpsRepository repository = AzureDevOpsRepository.of(delivery.base().repository())
            .orElseThrow(() -> new ForgeRepositoryNotFound(delivery.base()));
      if (delivery.description().body().value().length() > DESCRIPTION_LIMIT) {
         throw new PullRequestBodyTooLong(DESCRIPTION_LIMIT);
      }
      try {
         Target target = target(repository, delivery);
         target.checkRights(api);
         return new Writes(api, target, delivery).open();
      } catch (AzureDevOpsUnreachable unreachable) {
         throw new ForgeUnavailable(Forge.AZURE_DEVOPS, unreachable);
      }
   }

   private Target target(AzureDevOpsRepository repository, PullRequestDelivery delivery) {
      AzureDevOpsAnswer found = api.get(repository.path());
      if (found.is(404)) {
         throw new ForgeRepositoryNotFound(delivery.base());
      }
      JsonNode body = refusedWrite(found);
      return new Target(repository, body.path("id").asText(), body.path("project").path("id").asText(),
            body.path("webUrl").asText());
   }

   /** The repository the pull request is opened in, as Azure DevOps knows it. */
   private record Target(AzureDevOpsRepository repository, String id, String project, String web) {
      String path() {
         return repository.path(id);
      }

      /**
       * Refuses, before any write, when Foundry's identity may not create the branch
       * or contribute to the pull request. A token that may not ask (401, 403) leaves
       * the question to the writes.
       */
      void checkRights(AzureDevOpsApi api) {
         ObjectNode request = AzureDevOpsApi.JSON.createObjectNode().put("alwaysAllowAdministrators", false);
         ArrayNode evaluations = request.putArray("evaluations");
         WRITE_RIGHTS.forEach(right -> evaluations.addObject().put("securityNamespaceId", GIT_REPOSITORIES)
               .put("token", "repoV2/" + project + "/" + id).put("permissions", right));
         AzureDevOpsAnswer evaluated = api.post(repository.permissionEvaluation(), request);
         if (evaluated.forbidden()) {
            return;
         }
         JsonNode values = evaluated.succeededBody().path("evaluations");
         boolean granted = values.size() == WRITE_RIGHTS.size()
               && StreamSupport.stream(values.spliterator(), false).allMatch(value -> value.path("value").asBoolean());
         if (!granted) {
            throw new ForgePermissionMissing(CODE_WRITE);
         }
      }
   }

   /** The writes of one delivery, in order, on one repository. */
   private record Writes(AzureDevOpsApi api, Target target, PullRequestDelivery delivery) {
      OpenedPullRequest open() {
         String base = head(delivery.base().branch()).orElseThrow(() -> new ForgeRepositoryNotFound(delivery.base()));
         delivery.expected().forEach(file -> expect(file, base));
         if (head(delivery.branch()).isPresent()) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         ObjectNode push = push(base);
         createBranch(base);
         String commit = pushed(push, base);
         try {
            AzureDevOpsAnswer opened = api.post(target.path() + "/pullrequests", pullRequest());
            if (PULL_REQUEST_REFUSALS.stream().anyMatch(opened::refusedWith)) {
               throw new PullRequestRefused(Forge.AZURE_DEVOPS, delivery.branch());
            }
            String number = refusedWrite(opened).path("pullRequestId").asText();
            return new OpenedPullRequest(URI.create(target.web() + "/pullrequest/" + number), delivery.branch(),
                  pin(number, commit));
         } catch (RuntimeException notOpened) {
            deleteBranch(commit);
            throw notOpened;
         }
      }

      /**
       * The id Azure DevOps gave the pull request and the commit Foundry pushed, when
       * Azure DevOps named both (E4.3).
       */
      private static Optional<PullRequestPin> pin(String number, String commit) {
         return Optional.of(number).filter(given -> !given.isBlank()).filter(given -> !commit.isBlank())
               .map(given -> new PullRequestPin(given, new MergeCommit(commit)));
      }

      /**
       * The commit at the head of this branch; none when the repository has no such
       * branch. Azure DevOps lists the branches whose name starts with the filter:
       * only the one of exactly this name counts.
       */
      private Optional<String> head(BranchName branch) {
         String name = HEADS + branch.value();
         JsonNode refs = refusedWrite(
               api.get(target.path() + "/refs?filter=" + AzureDevOpsApi.encoded("heads/" + branch.value())))
               .path("value");
         return StreamSupport.stream(refs.spliterator(), false).filter(ref -> name.equals(ref.path("name").asText()))
               .map(ref -> ref.path("objectId").asText()).findFirst();
      }

      /**
       * Creates the branch at the base commit, only where no branch of that name
       * exists (from no commit): a branch someone holds is never moved.
       */
      private void createBranch(String base) {
         AzureDevOpsAnswer created = api.post(target.path() + "/refs", update(NO_COMMIT, base));
         if (created.forbidden()) {
            throw new ForgePermissionMissing(CODE_WRITE);
         }
         JsonNode result = created.body().path("value").path(0);
         if (created.succeeded() && result.path("success").asBoolean()) {
            return;
         }
         String status = result.path("updateStatus").asText(String.valueOf(created.status()));
         if (HELD.contains(status)) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         if (NOT_ALLOWED.contains(status)) {
            throw new ForgePermissionMissing(CODE_WRITE);
         }
         if (RULED_OUT.contains(status)) {
            throw new ForgeRulesRefused(delivery.branch());
         }
         throw new AzureDevOpsUnreachable("Azure DevOps did not create the branch: " + status);
      }

      /**
       * The push of one commit of every file onto the created branch, from the base
       * commit. Which files the base holds is read before the branch is created.
       */
      private ObjectNode push(String base) {
         ObjectNode push = AzureDevOpsApi.JSON.createObjectNode();
         push.putArray("refUpdates").addObject().put("name", HEADS + delivery.branch().value()).put("oldObjectId",
               base);
         ObjectNode commit = push.putArray("commits").addObject().put("comment",
               delivery.description().title().value());
         ArrayNode changes = commit.putArray("changes");
         delivery.files().stream().forEach(file -> change(changes.addObject(), file, base));
         return push;
      }

      /**
       * The commit the push left the branch at. Azure DevOps refuses a branch moved
       * meanwhile (TF401028) and a push its policies forbid (TF402455); the branch is
       * then deleted, from the base commit.
       */
      private String pushed(ObjectNode push, String base) {
         try {
            AzureDevOpsAnswer pushed = api.post(target.path() + "/pushes", push);
            if (pushed.refusedWith("TF401028")) {
               throw new PullRequestBranchExists(delivery.branch());
            }
            if (pushed.refusedWith("TF402455")) {
               throw new ForgeRulesRefused(delivery.branch());
            }
            return refusedWrite(pushed).path("commits").path(0).path("commitId").asText();
         } catch (RuntimeException notPushed) {
            deleteBranch(base);
            throw notPushed;
         }
      }

      private void change(ObjectNode change, ProposedFile file, String base) {
         String path = "/" + file.path();
         change.put("changeType", heldAt(path, base) ? "edit" : "add");
         change.putObject("item").put("path", path);
         change.putObject("newContent").put("content", file.content()).put("contentType", "rawtext");
      }

      /**
       * Refuses, before any write, a base commit that does not hold this file with
       * this content: the change was computed from a copy the base has moved away
       * from.
       */
      private void expect(BaseFile file, String base) {
         AzureDevOpsAnswer item = item("/" + file.path(), base);
         String held = item.is(404) ? ABSENT : refusedWrite(item).path("objectId").asText();
         if (!file.blob().value().equals(held)) {
            throw new TeamFolderOutdated(delivery.base(), file.path());
         }
      }

      private AzureDevOpsAnswer item(String path, String base) {
         return api.get(target.path() + "/items?path=" + AzureDevOpsApi.encoded(path)
               + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + base);
      }

      /** Whether the base commit holds this file already. */
      private boolean heldAt(String path, String base) {
         AzureDevOpsAnswer item = item(path, base);
         if (item.is(404)) {
            return false;
         }
         refusedWrite(item);
         return true;
      }

      /**
       * Best effort, from the commit Foundry left the branch at only: the refusal of
       * the push or of the pull request is what the person is told. A deletion Azure
       * DevOps refuses is logged with its status, never with the token.
       */
      private void deleteBranch(String commit) {
         String name = HEADS + delivery.branch().value();
         String status;
         try {
            AzureDevOpsAnswer deleted = api.post(target.path() + "/refs", update(commit, NO_COMMIT));
            JsonNode result = deleted.body().path("value").path(0);
            if (deleted.succeeded() && result.path("success").asBoolean()) {
               return;
            }
            status = result.path("updateStatus").asText(String.valueOf(deleted.status()));
         } catch (AzureDevOpsUnreachable unreachable) {
            status = "unreachable";
         }
         LOG.log(System.Logger.Level.WARNING, "The branch " + name + " was left in " + target.repository().named()
               + ": Azure DevOps did not delete it (" + status + ")");
      }

      /** The update of the proposal's branch from one commit to another. */
      private ArrayNode update(String from, String to) {
         ArrayNode update = AzureDevOpsApi.JSON.createArrayNode();
         update.addObject().put("name", HEADS + delivery.branch().value()).put("oldObjectId", from).put("newObjectId",
               to);
         return update;
      }

      private ObjectNode pullRequest() {
         return AzureDevOpsApi.JSON.createObjectNode().put("sourceRefName", HEADS + delivery.branch().value())
               .put("targetRefName", HEADS + delivery.base().branch().value())
               .put("title", delivery.description().title().value())
               .put("description", delivery.description().body().value());
      }
   }

   /**
    * The body of an accepted exchange; one where Azure DevOps refuses the token or
    * its identity (401, 403, or its sign-in page) names the right it needs.
    */
   private static JsonNode refusedWrite(AzureDevOpsAnswer answer) {
      if (answer.forbidden()) {
         throw new ForgePermissionMissing(CODE_WRITE);
      }
      return answer.succeededBody();
   }
}
