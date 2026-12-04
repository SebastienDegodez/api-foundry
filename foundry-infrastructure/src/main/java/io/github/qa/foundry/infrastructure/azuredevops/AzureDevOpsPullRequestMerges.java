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
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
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
 * sign-in page) is the missing right « Code (Read &amp; Write) ». The active
 * pull request from the branch onto the base is read
 * ({@code GET …/pullrequests?searchCriteria…}): none is closed; a draft waits;
 * {@code mergeStatus} {@code conflicts}, {@code rejectedByPolicy} or
 * {@code failure} is blocked; {@code succeeded} is ready once every enabled
 * blocking policy of the branch is {@code approved}
 * ({@code GET {project}/_apis/policy/evaluations}: builds, required reviewers,
 * statuses), and waits otherwise. The completion sends the head commit read as
 * {@code lastMergeSourceCommit}, with {@code bypassPolicy} false
 * ({@code PATCH …/pullrequests/{id}}): a head that moved is refused by Azure
 * DevOps (409), so is anything its policies forbid; Foundry never asks to
 * bypass them.
 */
final class AzureDevOpsPullRequestMerges implements PullRequestMerges {
   private static final String HEADS = "refs/heads/";
   private static final List<String> BLOCKED = List.of("conflicts", "rejectedByPolicy", "failure");

   private final AzureDevOpsApi api;

   AzureDevOpsPullRequestMerges(AzureDevOpsApi api) {
      this.api = api;
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestBranches pullRequest) {
      return exchange(pullRequest, target -> target.status(pullRequest));
   }

   @Override
   public ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus status) {
      return exchange(pullRequest, target -> target.complete(status));
   }

   private <T> T exchange(PullRequestBranches pullRequest, Function<Target, T> exchange) {
      AzureDevOpsRepository repository = AzureDevOpsRepository.of(pullRequest.base().repository())
            .orElseThrow(() -> new ForgeRepositoryNotFound(pullRequest.base()));
      try {
         AzureDevOpsAnswer found = api.get(repository.path());
         if (found.is(404)) {
            throw new ForgeRepositoryNotFound(pullRequest.base());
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
      ForgePullRequestStatus status(PullRequestBranches pullRequest) {
         JsonNode active = accepted(api.get(
               repository.path(id) + "/pullrequests?searchCriteria.status=active" + "&searchCriteria.sourceRefName="
                     + AzureDevOpsApi.encoded(HEADS + pullRequest.head().value()) + "&searchCriteria.targetRefName="
                     + AzureDevOpsApi.encoded(HEADS + pullRequest.base().branch().value())))
               .path("value").path(0);
         return Optional.of(active).filter(found -> found.has("pullRequestId")).map(this::read)
               .orElseGet(() -> ForgePullRequestStatus.closed("no active pull request"));
      }

      private ForgePullRequestStatus read(JsonNode pullRequest) {
         String number = pullRequest.path("pullRequestId").asText();
         String state = pullRequest.path("mergeStatus").asText("notSet");
         return new ForgePullRequestStatus(number, pullRequest.path("lastMergeSourceCommit").path("commitId").asText(),
               readiness(pullRequest, number, state), state);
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

      ForgeMergeResult complete(ForgePullRequestStatus status) {
         ObjectNode completion = AzureDevOpsApi.JSON.createObjectNode().put("status", "completed");
         completion.putObject("lastMergeSourceCommit").put("commitId", status.head());
         completion.putObject("completionOptions").put("bypassPolicy", false).put("deleteSourceBranch", true);
         AzureDevOpsAnswer completed = api.patch(repository.path(id) + "/pullrequests/" + status.number(), completion);
         if (completed.forbidden()) {
            throw new ForgePermissionMissing(AzureDevOpsPullRequests.CODE_WRITE);
         }
         if (completed.succeeded()) {
            return new ForgeMergeResult(ForgeMergeOutcome.MERGED,
                  completed.body().path("lastMergeCommit").path("commitId").asText(status.head()));
         }
         ForgeMergeOutcome outcome = completed.is(409) ? ForgeMergeOutcome.MOVED : ForgeMergeOutcome.REFUSED;
         return new ForgeMergeResult(outcome,
               completed.body().path("message").asText(String.valueOf(completed.status())));
      }
   }
}
