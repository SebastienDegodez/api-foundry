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
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

class AutomaticMergeTest {
   private static final ProposalId PROPOSAL = new ProposalId("7f3a9c2e");
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final Instant SINCE = Instant.parse("2026-12-04T11:02:00Z");
   private static final PullRequestLocation PULL_REQUEST = new PullRequestLocation(
         new PullRequestBranches(RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"),
               new BranchName("foundry/order-api-1.3-7f3a9c2e")),
         URI.create("https://github.com/payments/order-api/pull/42"),
         new PullRequestPin("42", new MergeCommit("8d2f3b6")));

   @Test
   void awaitsTheForgeForItsProposalOnly() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);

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
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);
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
      AutomaticMerge refused = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);
      AutomaticMerge closed = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);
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
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);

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

   @Test
   void pinsOnlyThePullRequestOfItsNumberAtTheCommitFoundryPushed() {
      PullRequestPin pin = PULL_REQUEST.pin();

      assertTrue(pin.pins("42", "8d2f3b6"));
      assertFalse(pin.pins("42", "c3d4e5f"), "a commit pushed since");
      assertFalse(pin.pins("43", "8d2f3b6"), "another pull request from the branch");
      assertThrows(IllegalArgumentException.class, () -> new PullRequestPin(" ", new MergeCommit("8d2f3b6")));
      assertThrows(IllegalArgumentException.class, () -> new PullRequestPin(null, new MergeCommit("8d2f3b6")));
      assertEquals(URI.create("https://github.com/payments/order-api/pull/42"), PULL_REQUEST.address());
      assertEquals("head-changed", MergeStopCause.HEAD_CHANGED.code());
   }

   @Test
   void awaitedLongerThanItsAgeOnlyPastIt() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);

      assertFalse(merge.awaitedLongerThan(Duration.ofDays(7), SINCE.plus(Duration.ofDays(7))));
      assertTrue(merge.awaitedLongerThan(Duration.ofDays(7), SINCE.plus(Duration.ofDays(7)).plusSeconds(1)));
   }

   @Test
   void isMergingOnceTheRuleAskedTheForgeStillAwaitingItsAnswer() {
      AutomaticMerge merge = AutomaticMerge.awaiting(PROPOSAL, PAYMENTS, PULL_REQUEST, SINCE);
      assertFalse(merge.mergeRequested());

      merge.requestMerge();

      assertTrue(merge.mergeRequested());
      assertTrue(merge.isAwaiting());
      assertEquals(new MergeStatus(MergeState.MERGING, new MergeOutcome(Optional.empty(), "")), merge.status());
      List<Verdict> journaled = new ArrayList<>();
      merge.merge(new MergeCommit("9f8e7d6c"), journaled::add);
      assertFalse(merge.mergeRequested());
      assertThrows(IllegalStateException.class, merge::requestMerge);
   }

   @Test
   void tellsARetargetedOrAPersonsMergeByItsCode() {
      assertEquals("base-changed", MergeStopCause.BASE_CHANGED.code());
      assertEquals("merged-by-person", MergeStopCause.MERGED_BY_PERSON.code());
   }
}
