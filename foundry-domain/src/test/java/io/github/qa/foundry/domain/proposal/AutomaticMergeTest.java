package io.github.qa.foundry.domain.proposal;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.net.URI;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

class AutomaticMergeTest {
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final PullRequestLocation PULL_REQUEST = new PullRequestLocation(
         new PullRequestBranches(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"),
               new BranchName("foundry/order-api-1.3-7f3a9c2e")),
         URI.create("https://github.com/payments/order-api/pull/42"));

   @Test
   void awaitsTheForgeForItsProposalOnly() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST);

      assertTrue(merge.isAwaiting());
      assertTrue(merge.isFor(PROPOSAL, PAYMENTS));
      assertFalse(merge.isFor(PROPOSAL, new TeamSpaceId("claims-team")));
      assertFalse(merge.isFor(new ProposalId("other"), PAYMENTS));
      assertEquals(PROPOSAL, merge.proposalId());
      assertEquals(PAYMENTS, merge.teamSpaceId());
      assertEquals(PULL_REQUEST, merge.pullRequest());
      assertEquals(new MergeStatus(MergeState.AWAITING, new MergeOutcome(Optional.empty(), "")), merge.status());
   }

   @Test
   void journalsTheMergeWithItsPullRequestAndCommitThenIsMergedForGood() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST);
      List<Verdict> journaled = new ArrayList<>();

      merge.merge(new MergeCommit("9f8e7d6c"), journaled::add);

      assertEquals(
            List.of(Verdict
                  .automaticallyMerged(new DecisionReason("https://github.com/payments/order-api/pull/42 · 9f8e7d6c"))),
            journaled);
      assertEquals(new MergeStatus(MergeState.MERGED, new MergeOutcome(Optional.empty(), "9f8e7d6c")), merge.status());
      assertFalse(merge.isAwaiting());
      assertThrows(IllegalStateException.class, () -> merge.stop(MergeStopCause.FORGE_REFUSED, "", journaled::add));
      assertEquals(1, journaled.size());
   }

   @Test
   void journalsWhyItStopsWithTheForgesWordsThenIsStoppedForGood() {
      AutomaticMerge refused = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST);
      AutomaticMerge closed = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST);
      List<Verdict> journaled = new ArrayList<>();

      refused.stop(MergeStopCause.FORGE_REFUSED, "Required status check is expected", journaled::add);
      closed.stop(MergeStopCause.PULL_REQUEST_CLOSED, null, journaled::add);

      assertEquals(List.of(
            Verdict.automaticMergeStopped(new DecisionReason("forge-refused · Required status check is expected")),
            Verdict.automaticMergeStopped(new DecisionReason("pull-request-closed"))), journaled);
      assertEquals(
            new MergeStatus(MergeState.STOPPED,
                  new MergeOutcome(Optional.of(MergeStopCause.FORGE_REFUSED), "Required status check is expected")),
            refused.status());
      assertThrows(IllegalStateException.class, () -> refused.merge(new MergeCommit("9f8e"), journaled::add));
   }

   @Test
   void aMergeTheJournalCouldNotKeepStillAwaits() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST);

      assertThrows(IllegalStateException.class, () -> merge.merge(new MergeCommit("9f8e"), verdict -> {
         throw new IllegalStateException("journal full");
      }));

      assertTrue(merge.isAwaiting());
   }

   @Test
   void aCommitHasAnIdentifierAndACauseACode() {
      assertThrows(IllegalArgumentException.class, () -> new MergeCommit(" "));
      assertThrows(IllegalArgumentException.class, () -> new MergeCommit(null));
      assertEquals("not-accepted-by-rule", MergeStopCause.NOT_ACCEPTED_BY_RULE.code());
   }
}
