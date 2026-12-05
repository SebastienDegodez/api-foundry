package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.AutomaticMerges;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.ForgeMergeOutcome;
import io.github.qa.foundry.application.proposal.port.ForgeMergeResult;
import io.github.qa.foundry.application.proposal.port.ForgePermissionMissing;
import io.github.qa.foundry.application.proposal.port.ForgePullRequestStatus;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.MergeReadiness;
import io.github.qa.foundry.application.proposal.port.PullRequestMerges;
import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.MergeCommit;
import io.github.qa.foundry.domain.proposal.MergeStopCause;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import java.time.Duration;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.function.Consumer;

/**
 * Handles {@link ScheduleAutomaticMerge} and {@link MergeAutomatically} (E4.3,
 * E1.13, PRD §11 Audit). A pull request Foundry opened is taken only when its
 * proposal qualifies then ({@link MergeEligibility}), and only once: a merge
 * already merged or stopped is kept as it is. Otherwise nothing is kept nor
 * journaled, it waits for a person as any other.
 * <p>
 * An awaiting merge is tried at once, then again on each retry, under the lock
 * of its proposal, which the cancellation of an automatic acceptance takes too.
 * The merge awaited the forge too long: stopped. The rules are read again, then
 * the forge's status of the pull request of the pinned number. The pull request
 * must still be the one Foundry opened, at the commit Foundry pushed, the one
 * the delivery checks and the secret check saw: any other head stops it for
 * good, so does a base other than the branch Foundry opened it on. Ready, the
 * rules are read once more, the merge is kept as asked, then it is merged
 * expecting that commit, never past what the forge protects. Found merged: the
 * rule's merge when the rule had asked for it (an answer or a journal that went
 * missing), journaled for the items the journal does not keep yet; a person's
 * otherwise, which stops it. Once asked, only the repository stops it before
 * the forge is read: a cancellation or a rule changed while the forge completes
 * the merge waits for the forge's word. A forge not ready yet, out of reach, or
 * completing the merge later leaves it awaiting; a rule no longer met, a pull
 * request closed, in conflict, moved, or a merge the forge refuses stop it for
 * good. Every merge and every stop is journaled for every item in the name of
 * the rule, before the merge changes. Nothing here ever fails the opening of a
 * pull request.
 */
public final class MergeAutomaticallyHandler {
   /** How long a merge awaits the forge by default before it is given up. */
   public static final Duration DEFAULT_MAXIMUM_AGE = Duration.ofDays(7);

   private static final System.Logger LOG = System.getLogger(MergeAutomaticallyHandler.class.getName());
   private static final Map<MergeReadiness, MergeStopCause> FORGE_STOPS = Map.of(MergeReadiness.CLOSED,
         MergeStopCause.PULL_REQUEST_CLOSED, MergeReadiness.BLOCKED, MergeStopCause.FORGE_CONFLICT,
         MergeReadiness.RETARGETED, MergeStopCause.BASE_CHANGED);
   /** What stops a merge at once, even one the forge may be completing. */
   private static final Set<MergeStopCause> REPOSITORY_HOLDS = Set.of(MergeStopCause.NOT_TEAM_REPOSITORY,
         MergeStopCause.SHARED_REPOSITORY);
   private static final Map<ForgeMergeOutcome, MergeStopCause> MERGE_STOPS = Map.of(ForgeMergeOutcome.MOVED,
         MergeStopCause.HEAD_CHANGED, ForgeMergeOutcome.REFUSED, MergeStopCause.FORGE_REFUSED);

   private final ProposalRepository proposals;
   private final AutomaticMerges merges;
   private final MergeEligibility eligibility;
   private final PullRequestMerges forge;
   private final DecisionJournal journal;
   private final DecisionClock clock;
   private final ProposalLocks locks;
   private final Duration maximumAge;

   public MergeAutomaticallyHandler(ProposalRepository proposals, AutomaticMerges merges, MergeEligibility eligibility,
         PullRequestMerges forge, DecisionJournal journal, DecisionClock clock) {
      this(proposals, merges, eligibility, forge, journal, clock, new ProposalLocks(), DEFAULT_MAXIMUM_AGE);
   }

   /**
    * Merges under these locks, shared with the cancellation of automatic
    * acceptances, giving up a merge that awaited the forge longer than that.
    */
   public MergeAutomaticallyHandler(ProposalRepository proposals, AutomaticMerges merges, MergeEligibility eligibility,
         PullRequestMerges forge, DecisionJournal journal, DecisionClock clock, ProposalLocks locks,
         Duration maximumAge) {
      this.proposals = proposals;
      this.merges = merges;
      this.eligibility = eligibility;
      this.forge = forge;
      this.journal = journal;
      this.clock = clock;
      this.locks = locks;
      this.maximumAge = maximumAge;
   }

   /**
    * Takes the pull request when its proposal qualifies and has no merge yet, then
    * tries it at once.
    */
   public void schedule(ScheduleAutomaticMerge command) {
      locks.run(command.proposalId(), command.teamSpaceId(), () -> {
         if (merges.find(command.proposalId(), command.teamSpaceId()).isPresent()) {
            return;
         }
         proposals.find(command.proposalId(), command.teamSpaceId())
               .filter(proposal -> eligibility
                     .holdOf(proposal, command.teamSpaceId(), command.pullRequest().branches().base().repository())
                     .isEmpty())
               .ifPresent(proposal -> {
                  AutomaticMerge merge = AutomaticMerge.awaiting(command.proposalId(), command.teamSpaceId(),
                        command.pullRequest(), clock.now());
                  merges.save(merge);
                  attempt(merge);
               });
      });
   }

   /** Tries the merge of that proposal again, while it awaits the forge. */
   public void handle(MergeAutomatically command) {
      locks.run(command.proposalId(), command.teamSpaceId(),
            () -> merges.find(command.proposalId(), command.teamSpaceId()).filter(AutomaticMerge::isAwaiting)
                  .ifPresent(this::attempt));
   }

   /** Tries again every merge awaiting the forge, each on its own. */
   public void retryAwaiting() {
      merges.awaiting().forEach(merge -> handle(new MergeAutomatically(merge.proposalId(), merge.teamSpaceId())));
   }

   private void attempt(AutomaticMerge merge) {
      try {
         proposals.find(merge.proposalId(), merge.teamSpaceId()).ifPresent(proposal -> tryMerge(merge, proposal));
      } catch (ForgePermissionMissing | ForgeRepositoryNotFound refused) {
         proposals.find(merge.proposalId(), merge.teamSpaceId())
               .ifPresent(proposal -> stop(merge, proposal, MergeStopCause.FORGE_REFUSED, refused.getMessage()));
      } catch (RuntimeException unexpected) {
         LOG.log(System.Logger.Level.WARNING, "The automatic merge of proposal {0} awaits the next retry: {1}",
               Printable.of(merge.proposalId().value()), Printable.of(unexpected.getMessage()));
      }
   }

   private void tryMerge(AutomaticMerge merge, Proposal proposal) {
      if (merge.awaitedLongerThan(maximumAge, clock.now())) {
         stop(merge, proposal, MergeStopCause.EXPIRED, maximumAge.toString());
         return;
      }
      Optional<MergeStopCause> hold = holdOf(merge, proposal)
            .filter(cause -> !merge.mergeRequested() || REPOSITORY_HOLDS.contains(cause));
      if (hold.isPresent()) {
         stop(merge, proposal, hold.get(), "");
         return;
      }
      PullRequestLocation pullRequest = merge.pullRequest();
      ForgePullRequestStatus status = forge.statusOf(pullRequest);
      if (!pullRequest.pin().pins(status.number(), status.head())) {
         stop(merge, proposal, MergeStopCause.HEAD_CHANGED, "#" + status.number() + " · " + status.head());
         return;
      }
      if (status.readiness() == MergeReadiness.MERGED) {
         mergedOnTheForge(merge, proposal, status.words());
      }
      Optional.ofNullable(FORGE_STOPS.get(status.readiness()))
            .ifPresent(cause -> stop(merge, proposal, cause, status.words()));
      if (status.readiness() == MergeReadiness.READY) {
         mergeIfStillQualified(merge);
      }
   }

   /**
    * Reads the proposal and the rules once more, right before the merge: a
    * cancellation or a rule changed while the forge answered stops it.
    */
   private void mergeIfStillQualified(AutomaticMerge merge) {
      proposals.find(merge.proposalId(), merge.teamSpaceId()).ifPresent(proposal -> {
         Optional<MergeStopCause> hold = holdOf(merge, proposal);
         hold.ifPresent(cause -> stop(merge, proposal, cause, ""));
         if (hold.isEmpty()) {
            merge.requestMerge();
            merges.save(merge);
            answered(merge, proposal, forge.merge(merge.pullRequest()));
         }
      });
   }

   private Optional<MergeStopCause> holdOf(AutomaticMerge merge, Proposal proposal) {
      return eligibility.holdOf(proposal, merge.teamSpaceId(), merge.pullRequest().branches().base().repository());
   }

   private void answered(AutomaticMerge merge, Proposal proposal, ForgeMergeResult result) {
      if (result.outcome() == ForgeMergeOutcome.MERGED) {
         merged(merge, proposal, result.words());
      }
      Optional.ofNullable(MERGE_STOPS.get(result.outcome()))
            .ifPresent(cause -> stop(merge, proposal, cause, result.words()));
   }

   /**
    * The forge says the pull request merged: the rule's merge when the rule asked
    * for it (an answer or a journal that went missing), a person's otherwise.
    */
   private void mergedOnTheForge(AutomaticMerge merge, Proposal proposal, String commit) {
      if (merge.mergeRequested()) {
         merged(merge, proposal, commit);
         return;
      }
      stop(merge, proposal, MergeStopCause.MERGED_BY_PERSON, commit);
   }

   private void merged(AutomaticMerge merge, Proposal proposal, String commit) {
      merge.merge(new MergeCommit(commit),
            verdict -> proposal.journalAutomaticMerge(verdict, clock.now(), journalOnce(merge)));
      merges.save(merge);
   }

   private void stop(AutomaticMerge merge, Proposal proposal, MergeStopCause cause, String words) {
      merge.stop(cause, words, verdict -> proposal.journalAutomaticMerge(verdict, clock.now(), journalOnce(merge)));
      merges.save(merge);
   }

   /**
    * Journals each item's decision unless the journal already keeps it: a journal
    * that failed half way is completed, never doubled.
    */
   private Consumer<ProposalItemDecided> journalOnce(AutomaticMerge merge) {
      List<ProposalItemDecided> kept = journal.decisions(merge.teamSpaceId());
      return decided -> {
         if (kept.stream().noneMatch(earlier -> earlier.item().equals(decided.item())
               && earlier.ruling().verdict().equals(decided.ruling().verdict()))) {
            journal.record(merge.teamSpaceId(), decided);
         }
      };
   }
}
