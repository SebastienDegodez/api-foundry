package io.github.qa.foundry.infrastructure.persistence.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.net.URI;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

class InMemoryAutomaticMergesTest {
   private static final PullRequestLocation PULL_REQUEST = new PullRequestLocation(
         new PullRequestBranches(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"),
               new BranchName("foundry/order-api-1.3-7f3a9c2e")),
         URI.create("https://github.com/payments/order-api/pull/42"));
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @Test
   void findsAMergeInItsTeamSpaceOnlyAndListsTheAwaitingOnes() {
      InMemoryAutomaticMerges merges = new InMemoryAutomaticMerges();
      AutomaticMerge awaiting = AutomaticMerge.awaiting(new ProposalId("a"), PAYMENTS, PULL_REQUEST);
      AutomaticMerge merged = AutomaticMerge.awaiting(new ProposalId("b"), PAYMENTS, PULL_REQUEST);
      merged.merge(new MergeCommit("9f8e7d6"), verdict -> {
      });

      merges.save(awaiting);
      merges.save(merged);

      assertEquals(Optional.of(awaiting), merges.find(new ProposalId("a"), PAYMENTS));
      assertEquals(Optional.empty(), merges.find(new ProposalId("a"), new TeamSpaceId("claims-team")));
      assertEquals(List.of(awaiting), merges.awaiting());
   }
}
