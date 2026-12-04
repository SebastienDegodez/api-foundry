package io.github.qa.foundry.application.feature.automaticmerge;

import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * Double of the forge gateways for automatic-merge.feature: it opens every pull
 * request as #42 of payments/order-api, answers the status the scenario
 * scripts, and merges into 9f8e7d6 unless the scenario scripts a moved head
 * (once) or a refusal. The GitHub and Azure DevOps adapters are proven against
 * Microcks by GitHubMergeIT and AzureDevOpsMergeIT.
 */
final class ScriptedForge implements PullRequestForge, PullRequestMerges {
   static final URI ADDRESS = URI.create("https://github.com/payments/order-api/pull/42");
   private static final String MERGE_COMMIT = "9f8e7d6";

   private final List<String> mergedHeads = new ArrayList<>();
   private ForgePullRequestStatus status = ForgePullRequestStatus.closed("no pull request");
   private Optional<ForgeMergeResult> nextMerge = Optional.empty();
   private int statusReads;

   void reports(MergeReadiness readiness, String head, String words) {
      status = new ForgePullRequestStatus("42", head, readiness, words);
   }

   void answersNextMerge(ForgeMergeOutcome outcome, String words) {
      nextMerge = Optional.of(new ForgeMergeResult(outcome, words));
   }

   List<String> mergedHeads() {
      return mergedHeads;
   }

   int statusReads() {
      return statusReads;
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      return new OpenedPullRequest(ADDRESS, delivery.branch());
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestBranches pullRequest) {
      statusReads++;
      return status;
   }

   @Override
   public ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus read) {
      ForgeMergeResult result = nextMerge.orElse(new ForgeMergeResult(ForgeMergeOutcome.MERGED, MERGE_COMMIT));
      nextMerge = Optional.empty();
      if (result.outcome() == ForgeMergeOutcome.MERGED) {
         mergedHeads.add(read.head());
      }
      return result;
   }
}
