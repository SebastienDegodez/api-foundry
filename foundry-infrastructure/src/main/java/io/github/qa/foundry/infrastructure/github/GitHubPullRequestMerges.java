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
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.List;
import java.util.Map;
import java.util.function.Function;

/**
 * Reads and merges, as the GitHub App, a pull request Foundry opened (E4.3):
 * the Anti-Corruption Layer between {@link PullRequestMerges} and GitHub's pull
 * request API. A repository of another forge, or one the App is not installed
 * on, is not reached. Every exchange holds the token of
 * {@link GitHubPullRequests}, limited to the repository with
 * {@code contents:write} and {@code pull_requests:write}: without them, nothing
 * is asked. The pull request is read by the number GitHub gave it when Foundry
 * opened it ({@code GET pulls/{number}}), with its head commit; one whose base
 * is no longer the branch Foundry opened it on is retargeted; an open one whose
 * {@code mergeable_state} is {@code clean} or {@code has_hooks} is ready
 * (mergeable, every required status green), {@code dirty} is blocked
 * (conflicts), anything else waits (required checks running or failing, a
 * review required, behind its base, a draft, not computed yet); a closed one is
 * merged when GitHub says so, with its merge commit, closed otherwise. The
 * merge sends only the commit Foundry pushed ({@code PUT pulls/{number}/merge}
 * with {@code sha}): GitHub refuses it when the head is another commit (409),
 * and refuses what its protections forbid (405, 422): Foundry never asks to
 * bypass them. Once merged, the branch Foundry created is deleted, as Azure
 * DevOps deletes it on completion; a deletion GitHub refuses leaves it.
 */
final class GitHubPullRequestMerges implements PullRequestMerges {
   private static final System.Logger LOG = System.getLogger(GitHubPullRequestMerges.class.getName());
   private static final List<String> WRITES = List.of("contents", "pull_requests");
   private static final List<String> READY = List.of("clean", "has_hooks");
   private static final Map<Integer, ForgeMergeOutcome> MERGE_ANSWERS = Map.of(200, ForgeMergeOutcome.MERGED, 409,
         ForgeMergeOutcome.MOVED);

   private final GitHubApp app;

   GitHubPullRequestMerges(GitHubApp app) {
      this.app = app;
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestLocation pullRequest) {
      return exchange(pullRequest, session -> session.status(pullRequest));
   }

   @Override
   public ForgeMergeResult merge(PullRequestLocation pullRequest) {
      return exchange(pullRequest, session -> session.merge(pullRequest));
   }

   private <T> T exchange(PullRequestLocation pullRequest, Function<Session, T> exchange) {
      try {
         if (pullRequest.branches().base().repository().forge() != Forge.GITHUB) {
            throw new ForgeRepositoryNotFound(pullRequest.branches().base());
         }
         Installation installation = app.installationOn(pullRequest.branches().base().repository())
               .orElseThrow(() -> new ForgeRepositoryNotFound(pullRequest.branches().base()));
         installation.missingWrite(WRITES).ifPresent(missing -> {
            throw new ForgePermissionMissing(missing);
         });
         InstallationToken token = app.tokenFor(installation, pullRequest.branches().base().repository(),
               GitHubApp.WRITE_PULL_REQUEST);
         return exchange
               .apply(new Session(app.api(), token, "/repos/" + pullRequest.branches().base().repository().value()));
      } catch (GitHubUnreachable unreachable) {
         throw new ForgeUnavailable(Forge.GITHUB, unreachable);
      }
   }

   /** The exchanges of one question on one repository, with one token. */
   private record Session(GitHubApi api, InstallationToken token, String repository) {
      ForgePullRequestStatus status(PullRequestLocation location) {
         JsonNode pullRequest = GitHubApp
               .succeeded(api.get(repository + "/pulls/" + location.pin().number(), token.value()));
         String head = pullRequest.path("head").path("sha").asText();
         String number = pullRequest.path("number").asText();
         String base = pullRequest.path("base").path("ref").asText();
         if (!location.branches().base().branch().value().equals(base)) {
            return new ForgePullRequestStatus(number, head, MergeReadiness.RETARGETED, base);
         }
         if (!"open".equals(pullRequest.path("state").asText())) {
            return pullRequest.path("merged").asBoolean()
                  ? new ForgePullRequestStatus(number, head, MergeReadiness.MERGED,
                        pullRequest.path("merge_commit_sha").asText())
                  : new ForgePullRequestStatus(number, head, MergeReadiness.CLOSED, "closed");
         }
         String state = pullRequest.path("mergeable_state").asText("unknown");
         return new ForgePullRequestStatus(number, head, readiness(state), state);
      }

      private static MergeReadiness readiness(String state) {
         if ("dirty".equals(state)) {
            return MergeReadiness.BLOCKED;
         }
         return READY.contains(state) ? MergeReadiness.READY : MergeReadiness.WAITING;
      }

      ForgeMergeResult merge(PullRequestLocation location) {
         GitHubAnswer merged = api.put(repository + "/pulls/" + location.pin().number() + "/merge", token.value(),
               GitHubApi.JSON.createObjectNode().put("sha", location.pin().head().value()));
         if (merged.is(403)) {
            throw new ForgePermissionMissing("contents:write");
         }
         ForgeMergeOutcome outcome = MERGE_ANSWERS.getOrDefault(merged.status(), ForgeMergeOutcome.REFUSED);
         if (outcome == ForgeMergeOutcome.MERGED) {
            deleteBranch(location);
            return new ForgeMergeResult(outcome, merged.body().path("sha").asText());
         }
         return new ForgeMergeResult(outcome, merged.body().path("message").asText(String.valueOf(merged.status())));
      }

      private void deleteBranch(PullRequestLocation location) {
         String branch = location.branches().head().value();
         try {
            GitHubAnswer deleted = api.delete(repository + "/git/refs/heads/" + branch, token.value());
            if (!deleted.succeeded()) {
               LOG.log(System.Logger.Level.INFO, "The merged branch {0} stays: GitHub answered {1}", branch,
                     deleted.status());
            }
         } catch (GitHubUnreachable unreachable) {
            LOG.log(System.Logger.Level.INFO, "The merged branch {0} stays: GitHub did not answer", branch);
         }
      }
   }
}
