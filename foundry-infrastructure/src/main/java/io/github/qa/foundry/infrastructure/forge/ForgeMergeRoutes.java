package io.github.qa.foundry.infrastructure.forge;

import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.ForgeUnavailable;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import io.github.qa.foundry.domain.shared.Forge;
import java.util.Map;
import java.util.Optional;

/**
 * The gateways that read and merge a pull request Foundry opened, one per
 * forge, behind the forge-neutral port (E4.3): a pull request is read and
 * merged by the gateway of its base repository's forge; a forge without a
 * gateway is unavailable.
 */
public final class ForgeMergeRoutes implements PullRequestMerges {
   private final Map<Forge, PullRequestMerges> merges;

   public ForgeMergeRoutes(Map<Forge, PullRequestMerges> merges) {
      this.merges = Map.copyOf(merges);
   }

   @Override
   public ForgePullRequestStatus statusOf(PullRequestBranches pullRequest) {
      return gateway(pullRequest).statusOf(pullRequest);
   }

   @Override
   public ForgeMergeResult merge(PullRequestBranches pullRequest, ForgePullRequestStatus status) {
      return gateway(pullRequest).merge(pullRequest, status);
   }

   private PullRequestMerges gateway(PullRequestBranches pullRequest) {
      Forge forge = pullRequest.base().repository().forge();
      return Optional.ofNullable(merges.get(forge)).orElseThrow(() -> new ForgeUnavailable(forge));
   }
}
