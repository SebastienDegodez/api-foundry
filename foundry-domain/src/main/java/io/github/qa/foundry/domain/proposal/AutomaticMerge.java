package io.github.qa.foundry.domain.proposal;

import java.time.Duration;
import java.time.Instant;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.function.Consumer;

/**
 * Aggregate root: the merge, by the team's explicit rule, of the pull request
 * Foundry opened for a proposal (E4.3, E1.13). It awaits the forge until it is
 * merged or stopped, once and for good; each outcome is journaled, in the name
 * of the rule, before it changes the state (PRD §11 Audit). It is merging once
 * the rule asked the forge to merge it, and still awaits the forge then.
 */
public final class AutomaticMerge {
   private final MergeSubject subject;
   private MergeStatus status;

   private AutomaticMerge(MergeSubject subject, MergeStatus status) {
      this.subject = subject;
      this.status = status;
   }

   /**
    * The merge of this pull request of this proposal, awaiting the forge since
    * then.
    */
   public static AutomaticMerge awaiting(ProposalId proposal, TeamSpaceId teamSpace, PullRequestLocation pullRequest,
         Instant since) {
      return new AutomaticMerge(
            new MergeSubject(new ProposalIdentity(proposal, teamSpace), new MergeTarget(pullRequest, since)),
            MergeStatus.AWAITING);
   }

   /** Whether this is the merge of that proposal of that team space (P-I4). */
   public boolean isFor(ProposalId proposal, TeamSpaceId teamSpace) {
      return subject.proposal().equals(new ProposalIdentity(proposal, teamSpace));
   }

   public ProposalId proposalId() {
      return subject.proposal().id();
   }

   public TeamSpaceId teamSpaceId() {
      return subject.proposal().teamSpaceId();
   }

   public PullRequestLocation pullRequest() {
      return subject.target().pullRequest();
   }

   /** Whether it began to await the forge longer ago than that, at that moment. */
   public boolean awaitedLongerThan(Duration age, Instant now) {
      return subject.target().since().plus(age).isBefore(now);
   }

   public synchronized MergeStatus status() {
      return status;
   }

   /** Whether it still awaits the forge, asked to merge or not yet. */
   public synchronized boolean isAwaiting() {
      return status.state() == MergeState.AWAITING || mergeRequested();
   }

   /**
    * Whether the rule asked the forge to merge it: only then is a pull request
    * found merged the rule's merge, and not a person's.
    */
   public synchronized boolean mergeRequested() {
      return status.state() == MergeState.MERGING;
   }

   /**
    * The rule is about to ask the forge to merge it: kept before the forge is
    * asked, so a merge whose answer or journal went missing is still known as the
    * rule's. Refused unless awaiting.
    */
   public synchronized void requestMerge() {
      requireAwaiting();
      status = MergeStatus.MERGING;
   }

   /**
    * The forge merged the pull request into that commit: journaled with the pull
    * request and the commit, then merged. Refused unless awaiting.
    */
   public synchronized void merge(MergeCommit commit, Consumer<Verdict> journal) {
      requireAwaiting();
      journal.accept(Verdict.automaticallyMerged(new DecisionReason(pullRequest().address() + " · " + commit.value())));
      status = MergeStatus.merged(commit);
   }

   /**
    * The rule gives the merge up, for that cause, with the forge's words, if any:
    * journaled, then stopped for good. Refused unless awaiting.
    */
   public synchronized void stop(MergeStopCause cause, String words, Consumer<Verdict> journal) {
      requireAwaiting();
      MergeStatus stopped = MergeStatus.stopped(cause, words);
      journal.accept(Verdict.automaticMergeStopped(new DecisionReason(reason(cause, stopped.outcome()))));
      status = stopped;
   }

   private static String reason(MergeStopCause cause, MergeOutcome outcome) {
      return outcome.words().isBlank() ? cause.code() : cause.code() + " · " + outcome.words();
   }

   private void requireAwaiting() {
      if (!isAwaiting()) {
         throw new IllegalStateException("An automatic merge changes once, while it awaits the forge");
      }
   }
}
