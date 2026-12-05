package io.github.qa.foundry.application.feature.automaticmerge;

import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.proposal.PullRequestPin;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * Double of the forge gateways for automatic-merge.feature: it opens every pull
 * request as #42 of payments/order-api at the commit a1b2c3d Foundry pushed,
 * answers the status the scenario scripts (#42 unless it scripts another
 * number), runs what the scenario does while the status is read, and merges
 * into 9f8e7d6 unless the scenario scripts a moved head or a refusal. The
 * GitHub and Azure DevOps adapters are proven against Microcks by
 * GitHubConnectorIT and AzureDevOpsConnectorIT.
 */
final class ScriptedForge implements PullRequestForge, PullRequestMerges {
   static final URI ADDRESS = URI.create("https://github.com/payments/order-api/pull/42");
   static final String PUSHED = "a1b2c3d";
   private static final String NUMBER = "42";
   private static final String MERGE_COMMIT = "9f8e7d6";

   private final List<String> mergedHeads = new ArrayList<>();
   private ForgePullRequestStatus status = new ForgePullRequestStatus(NUMBER, PUSHED, MergeReadiness.CLOSED,
         "no pull request");
   private Optional<ForgeMergeResult> nextMerge = Optional.empty();
   private Runnable whileRead = () -> {
   };
   private int statusReads;

   void reports(MergeReadiness readiness, String head, String words) {
      reports(NUMBER, readiness, head, words);
   }

   void reports(String number, MergeReadiness readiness, String head, String words) {
      status = new ForgePullRequestStatus(number, head, readiness, words);
   }

   void answersNextMerge(ForgeMergeOutcome outcome, String words) {
      nextMerge = Optional.of(new ForgeMergeResult(outcome, words));
   }

   /** What happens, once, while Foundry reads the status. */
   void whileTheStatusIsRead(Runnable happening) {
      whileRead = happening;
   }

   List<String> mergedHeads() {
      return mergedHeads;
   }

   int statusReads() {
      return statusReads;
   }

   @Override
   public OpenedPullRequest open(PullRequestDelivery delivery) {
      return new OpenedPullRequest(ADDRESS, delivery.branch(),
            Optional.of(new PullRequestPin(NUMBER, new MergeCommit(PUSHED))));
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestLocation pullRequest) {
      statusReads++;
      Runnable happening = whileRead;
      whileRead = () -> {
      };
      happening.run();
      return status;
   }

   @Override
   public ForgeMergeResult merge(PullRequestLocation pullRequest) {
      ForgeMergeResult result = nextMerge.orElse(new ForgeMergeResult(ForgeMergeOutcome.MERGED, MERGE_COMMIT));
      nextMerge = Optional.empty();
      if (result.outcome() == ForgeMergeOutcome.MERGED) {
         mergedHeads.add(pullRequest.pin().head().value());
         status = new ForgePullRequestStatus(status.number(), status.head(), MergeReadiness.MERGED, result.words());
      }
      return result;
   }
}
