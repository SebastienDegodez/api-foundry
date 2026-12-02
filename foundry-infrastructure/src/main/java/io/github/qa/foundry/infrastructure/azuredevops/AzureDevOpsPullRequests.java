package io.github.qa.foundry.infrastructure.azuredevops;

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
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestBodyTooLong;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import java.util.stream.StreamSupport;

/**
 * Opens a pull request on Azure DevOps with Foundry's token (E1.5): the
 * Anti-Corruption Layer between a {@link PullRequestDelivery} and the Azure
 * DevOps REST API. A repository of another forge is not reached. A description
 * longer than Azure DevOps keeps (4,000 characters) is refused before anything
 * is sent ({@link PullRequestBodyTooLong}): the reviewed text is never cut.
 * Then the repository is found (its id, its project's id and its web address),
 * and Azure DevOps evaluates, for Foundry's identity on it, the rights « Create
 * branch » and « Contribute to pull requests »: one missing, or a token refused
 * for that question, is the missing right « Code (Read &amp; Write) » and
 * nothing is written ({@link ForgePermissionMissing}). Then the head of the
 * base branch is read and the proposal's branch must not exist; one push
 * creates that branch from the base commit with one commit of every file
 * (added, or edited when the base holds it) whose message is the pull request
 * title; then the pull request with the frozen title and description. A
 * reference is only ever created from the base commit, or deleted from the
 * pushed commit: never forced. A pull request Azure DevOps does not open has
 * its branch deleted, so nothing is left behind.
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
      JsonNode body = found.succeededBody();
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
       * or contribute to the pull request.
       */
      void checkRights(AzureDevOpsApi api) {
         ObjectNode request = AzureDevOpsApi.JSON.createObjectNode().put("alwaysAllowAdministrators", false);
         ArrayNode evaluations = request.putArray("evaluations");
         WRITE_RIGHTS.forEach(right -> evaluations.addObject().put("securityNamespaceId", GIT_REPOSITORIES)
               .put("token", "repoV2/" + project + "/" + id).put("permissions", right));
         AzureDevOpsAnswer evaluated = api.post(repository.permissionEvaluation(), request);
         JsonNode values = refusedWrite(evaluated).path("evaluations");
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
         if (head(delivery.branch()).isPresent()) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         String commit = push(base);
         try {
            JsonNode pullRequest = refusedWrite(api.post(target.path() + "/pullrequests", pullRequest()));
            return new OpenedPullRequest(
                  URI.create(target.web() + "/pullrequest/" + pullRequest.path("pullRequestId").asText()),
                  delivery.branch());
         } catch (RuntimeException notOpened) {
            deleteBranch(commit);
            throw notOpened;
         }
      }

      /**
       * The commit at the head of this branch; none when the repository has no such
       * branch. Azure DevOps lists the branches whose name starts with the filter:
       * only the one of exactly this name counts.
       */
      private Optional<String> head(BranchName branch) {
         String name = HEADS + branch.value();
         JsonNode refs = api.get(target.path() + "/refs?filter=" + AzureDevOpsApi.encoded("heads/" + branch.value()))
               .succeededBody().path("value");
         return StreamSupport.stream(refs.spliterator(), false).filter(ref -> name.equals(ref.path("name").asText()))
               .map(ref -> ref.path("objectId").asText()).findFirst();
      }

      /**
       * Creates the branch from the base commit, with one commit of every file. Azure
       * DevOps refuses a branch that exists already (TF401028) and a branch its
       * policies forbid (TF402455).
       */
      private String push(String base) {
         ObjectNode push = AzureDevOpsApi.JSON.createObjectNode();
         push.putArray("refUpdates").addObject().put("name", HEADS + delivery.branch().value()).put("oldObjectId",
               base);
         ObjectNode commit = push.putArray("commits").addObject().put("comment",
               delivery.description().title().value());
         ArrayNode changes = commit.putArray("changes");
         delivery.files().stream().forEach(file -> change(changes.addObject(), file, base));
         AzureDevOpsAnswer pushed = api.post(target.path() + "/pushes", push);
         if (pushed.refusedWith("TF401028")) {
            throw new PullRequestBranchExists(delivery.branch());
         }
         if (pushed.refusedWith("TF402455")) {
            throw new ForgeRulesRefused(delivery.branch());
         }
         return refusedWrite(pushed).path("commits").path(0).path("commitId").asText();
      }

      private void change(ObjectNode change, ProposedFile file, String base) {
         String path = "/" + file.path();
         change.put("changeType", heldAt(path, base) ? "edit" : "add");
         change.putObject("item").put("path", path);
         change.putObject("newContent").put("content", file.content()).put("contentType", "rawtext");
      }

      /** Whether the base commit holds this file already. */
      private boolean heldAt(String path, String base) {
         AzureDevOpsAnswer item = api.get(target.path() + "/items?path=" + AzureDevOpsApi.encoded(path)
               + "&versionDescriptor.versionType=commit&versionDescriptor.version=" + base);
         if (item.is(404)) {
            return false;
         }
         item.succeededBody();
         return true;
      }

      /**
       * Best effort, from the pushed commit only: the refusal of the pull request is
       * what the person is told.
       */
      private void deleteBranch(String commit) {
         ArrayNode update = AzureDevOpsApi.JSON.createArrayNode();
         update.addObject().put("name", HEADS + delivery.branch().value()).put("oldObjectId", commit).put("newObjectId",
               NO_COMMIT);
         try {
            api.post(target.path() + "/refs", update);
         } catch (AzureDevOpsUnreachable ignored) {
            // The branch stays; the refusal of the pull request is still told.
         }
      }

      private ObjectNode pullRequest() {
         return AzureDevOpsApi.JSON.createObjectNode().put("sourceRefName", HEADS + delivery.branch().value())
               .put("targetRefName", HEADS + delivery.base().branch().value())
               .put("title", delivery.description().title().value())
               .put("description", delivery.description().body().value());
      }
   }

   /**
    * The body of an accepted exchange; one Azure DevOps refuses the token or its
    * identity (401, 403) names the right it needs.
    */
   private static JsonNode refusedWrite(AzureDevOpsAnswer answer) {
      if (answer.forbidden()) {
         throw new ForgePermissionMissing(CODE_WRITE);
      }
      return answer.succeededBody();
   }
}
