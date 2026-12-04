package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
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
import java.net.URLEncoder;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Function;

/**
 * Reads and merges, as the GitHub App, a pull request Foundry opened (E4.3):
 * the Anti-Corruption Layer between {@link PullRequestMerges} and GitHub's pull
 * request API. A repository of another forge, or one the App is not installed
 * on, is not reached. Every exchange holds the token of
 * {@link GitHubPullRequests}, limited to the repository with
 * {@code contents:write} and {@code pull_requests:write}: without them, nothing
 * is asked. The open pull request from {@code {owner}:{branch}} onto the base
 * ({@code GET pulls}) is read with its {@code mergeable_state}
 * ({@code GET pulls/{number}}): {@code clean} and {@code has_hooks} are ready
 * (mergeable, every required status green), {@code dirty} is blocked
 * (conflicts), a closed one is closed, anything else waits (required checks
 * running or failing, a review required, behind its base, a draft, not computed
 * yet). The merge sends only the head commit read
 * ({@code PUT pulls/{number}/merge} with {@code sha}): GitHub refuses it when
 * the head moved (409), and refuses what its protections forbid (405, 422):
 * Foundry never asks to bypass them.
 */
final class GitHubPullRequestMerges implements PullRequestMerges {
   private static final List<String> WRITES = List.of("contents", "pull_requests");
   private static final List<String> READY = List.of("clean", "has_hooks");
   private static final Map<Integer, ForgeMergeOutcome> MERGE_ANSWERS = Map.of(200, ForgeMergeOutcome.MERGED, 409,
         ForgeMergeOutcome.MOVED);

   private final GitHubApp app;

   GitHubPullRequestMerges(GitHubApp app) {
      this.app = app;
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestBranches pullRequest) {
      return exchange(pullRequest, session -> session.status(pullRequest));
   }

   @Override
   public ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus status) {
      return exchange(pullRequest, session -> session.merge(status));
   }

   private <T> T exchange(PullRequestBranches pullRequest, Function<Session, T> exchange) {
      try {
         if (pullRequest.base().repository().forge() != Forge.GITHUB) {
            throw new ForgeRepositoryNotFound(pullRequest.base());
         }
         Installation installation = app.installationOn(pullRequest.base().repository())
               .orElseThrow(() -> new ForgeRepositoryNotFound(pullRequest.base()));
         installation.missingWrite(WRITES).ifPresent(missing -> {
            throw new ForgePermissionMissing(missing);
         });
         InstallationToken token = app.tokenFor(installation, pullRequest.base().repository(),
               GitHubApp.WRITE_PULL_REQUEST);
         return exchange.apply(new Session(app.api(), token, "/repos/" + pullRequest.base().repository().value()));
      } catch (GitHubUnreachable unreachable) {
         throw new ForgeUnavailable(Forge.GITHUB, unreachable);
      }
   }

   /** The exchanges of one question on one repository, with one token. */
   private record Session(GitHubApi api, InstallationToken token, String repository) {
      ForgePullRequestStatus status(PullRequestBranches pullRequest) {
         String owner = repository.split("/")[2];
         JsonNode open = GitHubApp.succeeded(
               api.get(repository + "/pulls?state=open&head=" + encoded(owner + ":" + pullRequest.head().value())
                     + "&base=" + encoded(pullRequest.base().branch().value()), token.value()));
         return Optional.ofNullable(open.path(0).get("number")).map(JsonNode::asText).map(this::read)
               .orElseGet(() -> ForgePullRequestStatus.closed("no open pull request"));
      }

      private ForgePullRequestStatus read(String number) {
         JsonNode pullRequest = GitHubApp.succeeded(api.get(repository + "/pulls/" + number, token.value()));
         String state = pullRequest.path("mergeable_state").asText("unknown");
         return new ForgePullRequestStatus(number, pullRequest.path("head").path("sha").asText(),
               readiness(pullRequest, state), state);
      }

      private static MergeReadiness readiness(JsonNode pullRequest, String state) {
         if (!"open".equals(pullRequest.path("state").asText())) {
            return MergeReadiness.CLOSED;
         }
         if ("dirty".equals(state)) {
            return MergeReadiness.BLOCKED;
         }
         return READY.contains(state) ? MergeReadiness.READY : MergeReadiness.WAITING;
      }

      ForgeMergeResult merge(ForgePullRequestStatus status) {
         GitHubAnswer merged = api.put(repository + "/pulls/" + status.number() + "/merge", token.value(),
               GitHubApi.JSON.createObjectNode().put("sha", status.head()));
         if (merged.is(403)) {
            throw new ForgePermissionMissing("contents:write");
         }
         ForgeMergeOutcome outcome = MERGE_ANSWERS.getOrDefault(merged.status(), ForgeMergeOutcome.REFUSED);
         String words = outcome == ForgeMergeOutcome.MERGED
               ? merged.body().path("sha").asText()
               : merged.body().path("message").asText(String.valueOf(merged.status()));
         return new ForgeMergeResult(outcome, words);
      }

      private static String encoded(String value) {
         return URLEncoder.encode(value, StandardCharsets.UTF_8);
      }
   }
}
