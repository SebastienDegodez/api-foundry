package io.github.qa.foundry.infrastructure.azuredevops;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;
import java.util.stream.StreamSupport;

/**
 * Reads and completes, with Foundry's token, a pull request Foundry opened on
 * Azure DevOps (E4.3): the Anti-Corruption Layer between
 * {@link PullRequestMerges} and the Azure DevOps REST API. A repository of
 * another forge is not reached; a token Azure DevOps refuses (401, 403, its
 * sign-in page) is the missing right « Code (Read &amp; Write) ». The pull
 * request is read by the id Azure DevOps gave it when Foundry opened it
 * ({@code GET …/pullrequests/{id}}), with its head commit
 * ({@code lastMergeSourceCommit}): one whose {@code targetRefName} is no longer
 * the branch Foundry opened it on is retargeted; {@code completed} is merged,
 * with its {@code lastMergeCommit}; {@code abandoned} is closed; an active one
 * that is a draft waits; {@code mergeStatus} {@code conflicts},
 * {@code rejectedByPolicy} or {@code failure} is blocked; {@code succeeded} is
 * ready once every enabled blocking policy of the branch is {@code approved}
 * ({@code GET {project}/_apis/policy/evaluations}: builds, required reviewers,
 * statuses), and waits otherwise. The completion sends the commit Foundry
 * pushed as {@code lastMergeSourceCommit}, with {@code bypassPolicy} false
 * ({@code PATCH …/pullrequests/{id}}): another head is refused by Azure DevOps
 * (409), so is anything its policies forbid; Foundry never asks to bypass them.
 * The completion is merged only when Azure DevOps answers it {@code completed}
 * with its merge commit; still active, it is pending, and a later read tells
 * whether Azure DevOps completed or abandoned it.
 */
final class AzureDevOpsPullRequestMerges implements PullRequestMerges {
   private static final List<String> BLOCKED = List.of("conflicts", "rejectedByPolicy", "failure");
   private static final String COMPLETED = "completed";
   private static final String HEADS = "refs/heads/";

   private final AzureDevOpsApi api;

   AzureDevOpsPullRequestMerges(AzureDevOpsApi api) {
      this.api = api;
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestLocation pullRequest) {
      return exchange(pullRequest, target -> target.status(pullRequest));
   }

   @Override
   public ForgeMergeResult merge(PullRequestLocation pullRequest) {
      return exchange(pullRequest, target -> target.complete(pullRequest));
   }

   private <T> T exchange(PullRequestLocation pullRequest, Function<Target, T> exchange) {
      AzureDevOpsRepository repository = AzureDevOpsRepository.of(pullRequest.branches().base().repository())
            .orElseThrow(() -> new ForgeRepositoryNotFound(pullRequest.branches().base()));
      try {
         AzureDevOpsAnswer found = api.get(repository.path());
         if (found.is(404)) {
            throw new ForgeRepositoryNotFound(pullRequest.branches().base());
         }
         JsonNode body = accepted(found);
         return exchange
               .apply(new Target(api, repository, body.path("id").asText(), body.path("project").path("id").asText()));
      } catch (AzureDevOpsUnreachable unreachable) {
         throw new ForgeUnavailable(Forge.AZURE_DEVOPS, unreachable);
      }
   }

   private static JsonNode accepted(AzureDevOpsAnswer answer) {
      if (answer.forbidden()) {
         throw new ForgePermissionMissing(AzureDevOpsPullRequests.CODE_WRITE);
      }
      return answer.succeededBody();
   }

   /** The repository the pull request lives in, as Azure DevOps knows it. */
   private record Target(AzureDevOpsApi api, AzureDevOpsRepository repository, String id, String project) {
      ForgePullRequestStatus status(PullRequestLocation location) {
         JsonNode pullRequest = accepted(api.get(pullRequestPath(location)));
         String number = pullRequest.path("pullRequestId").asText();
         String head = pullRequest.path("lastMergeSourceCommit").path("commitId").asText();
         String status = pullRequest.path("status").asText();
         String base = pullRequest.path("targetRefName").asText();
         if (!(HEADS + location.branches().base().branch().value()).equals(base)) {
            return new ForgePullRequestStatus(number, head, MergeReadiness.RETARGETED,
                  base.startsWith(HEADS) ? base.substring(HEADS.length()) : base);
         }
         if (COMPLETED.equals(status)) {
            return new ForgePullRequestStatus(number, head, MergeReadiness.MERGED,
                  pullRequest.path("lastMergeCommit").path("commitId").asText());
         }
         if (!"active".equals(status)) {
            return new ForgePullRequestStatus(number, head, MergeReadiness.CLOSED, status);
         }
         String state = pullRequest.path("mergeStatus").asText("notSet");
         return new ForgePullRequestStatus(number, head, readiness(pullRequest, number, state), state);
      }

      private String pullRequestPath(PullRequestLocation location) {
         return repository.path(id) + "/pullrequests/" + location.pin().number();
      }

      private MergeReadiness readiness(JsonNode pullRequest, String number, String state) {
         if (BLOCKED.contains(state)) {
            return MergeReadiness.BLOCKED;
         }
         boolean ready = !pullRequest.path("isDraft").asBoolean() && "succeeded".equals(state)
               && policiesApproved(number);
         return ready ? MergeReadiness.READY : MergeReadiness.WAITING;
      }

      /** Whether every enabled blocking policy of the pull request is approved. */
      private boolean policiesApproved(String number) {
         JsonNode evaluations = accepted(api.get(repository.policyEvaluations() + "?artifactId="
               + AzureDevOpsApi.encoded("vstfs:///CodeReview/CodeReviewId/" + project + "/" + number))).path("value");
         return StreamSupport.stream(evaluations.spliterator(), false)
               .filter(evaluation -> evaluation.path("configuration").path("isEnabled").asBoolean()
                     && evaluation.path("configuration").path("isBlocking").asBoolean())
               .allMatch(evaluation -> "approved".equals(evaluation.path("status").asText()));
      }

      ForgeMergeResult complete(PullRequestLocation location) {
         ObjectNode completion = AzureDevOpsApi.JSON.createObjectNode().put("status", COMPLETED);
         completion.putObject("lastMergeSourceCommit").put("commitId", location.pin().head().value());
         completion.putObject("completionOptions").put("bypassPolicy", false).put("deleteSourceBranch", true);
         AzureDevOpsAnswer completed = api.patch(pullRequestPath(location), completion);
         if (completed.forbidden()) {
            throw new ForgePermissionMissing(AzureDevOpsPullRequests.CODE_WRITE);
         }
         if (completed.succeeded()) {
            return mergeCommit(completed.body()).map(commit -> new ForgeMergeResult(ForgeMergeOutcome.MERGED, commit))
                  .orElseGet(() -> new ForgeMergeResult(ForgeMergeOutcome.PENDING,
                        completed.body().path("status").asText("active")));
         }
         ForgeMergeOutcome outcome = completed.is(409) ? ForgeMergeOutcome.MOVED : ForgeMergeOutcome.REFUSED;
         return new ForgeMergeResult(outcome,
               completed.body().path("message").asText(String.valueOf(completed.status())));
      }

      /** The merge commit of a pull request Azure DevOps says completed. */
      private static Optional<String> mergeCommit(JsonNode pullRequest) {
         return Optional.of(pullRequest).filter(body -> COMPLETED.equals(body.path("status").asText()))
               .map(body -> body.path("lastMergeCommit").path("commitId").asText()).filter(commit -> !commit.isBlank());
      }
   }
}
