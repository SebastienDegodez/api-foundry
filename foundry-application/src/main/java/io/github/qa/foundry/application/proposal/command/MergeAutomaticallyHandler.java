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
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestBranches;
import java.util.Map;
import java.util.Optional;

/**
 * Handles {@link ScheduleAutomaticMerge} and {@link MergeAutomatically} (E4.3,
 * E1.13, PRD §11 Audit). A pull request Foundry opened is taken only when its
 * proposal qualifies then ({@link MergeEligibility}): otherwise nothing is kept
 * nor journaled, it waits for a person as any other. An awaiting merge is tried
 * at once, then again on each retry, one at a time: the rules are read again
 * first, then the forge's status; a pull request the forge reports ready is
 * merged with the head commit just read, never past what the forge protects. A
 * forge that is not ready yet, out of reach, or whose head moved during the
 * merge leaves it awaiting; a rule no longer met, a pull request closed, in
 * conflict, or a merge the forge refuses stop it for good. Every merge and
 * every stop is journaled for every item in the name of the rule, before the
 * merge changes. Nothing here ever fails the opening of a pull request.
 */
public final class MergeAutomaticallyHandler {
   private static final System.Logger LOG = System.getLogger(MergeAutomaticallyHandler.class.getName());
   private static final Map<MergeReadiness, MergeStopCause> FORGE_STOPS = Map.of(MergeReadiness.CLOSED,
         MergeStopCause.PULL_REQUEST_CLOSED, MergeReadiness.BLOCKED, MergeStopCause.FORGE_CONFLICT);

   private final ProposalRepository proposals;
   private final AutomaticMerges merges;
   private final MergeEligibility eligibility;
   private final PullRequestMerges forge;
   private final DecisionJournal journal;
   private final DecisionClock clock;

   public MergeAutomaticallyHandler(ProposalRepository proposals, AutomaticMerges merges, MergeEligibility eligibility,
         PullRequestMerges forge, DecisionJournal journal, DecisionClock clock) {
      this.proposals = proposals;
      this.merges = merges;
      this.eligibility = eligibility;
      this.forge = forge;
      this.journal = journal;
      this.clock = clock;
   }

   /**
    * Takes the pull request when its proposal qualifies, then tries it at once.
    */
   public synchronized void schedule(ScheduleAutomaticMerge command) {
      proposals.find(command.proposalId(), command.teamSpaceId())
            .filter(proposal -> eligibility
                  .holdOf(proposal, command.teamSpaceId(), command.pullRequest().branches().base().repository())
                  .isEmpty())
            .ifPresent(proposal -> {
               AutomaticMerge merge = AutomaticMerge.awaiting(command.proposalId(), command.teamSpaceId(),
                     command.pullRequest());
               merges.save(merge);
               attempt(merge, proposal);
            });
   }

   /** Tries the merge of that proposal again, while it awaits the forge. */
   public synchronized void handle(MergeAutomatically command) {
      merges.find(command.proposalId(), command.teamSpaceId()).filter(AutomaticMerge::isAwaiting)
            .ifPresent(merge -> proposals.find(command.proposalId(), command.teamSpaceId())
                  .ifPresent(proposal -> attempt(merge, proposal)));
   }

   /** Tries again every merge awaiting the forge, each on its own. */
   public void retryAwaiting() {
      merges.awaiting().forEach(merge -> handle(new MergeAutomatically(merge.proposalId(), merge.teamSpaceId())));
   }

   private void attempt(AutomaticMerge merge, Proposal proposal) {
      try {
         tryMerge(merge, proposal);
      } catch (ForgePermissionMissing | ForgeRepositoryNotFound refused) {
         stop(merge, proposal, MergeStopCause.FORGE_REFUSED, refused.getMessage());
      } catch (RuntimeException unexpected) {
         LOG.log(System.Logger.Level.WARNING, "The automatic merge of proposal " + merge.proposalId().value()
               + " awaits the next retry: " + unexpected.getMessage());
      }
   }

   private void tryMerge(AutomaticMerge merge, Proposal proposal) {
      PullRequestBranches branches = merge.pullRequest().branches();
      Optional<MergeStopCause> hold = eligibility.holdOf(proposal, merge.teamSpaceId(), branches.base().repository());
      if (hold.isPresent()) {
         stop(merge, proposal, hold.get(), "");
         return;
      }
      ForgePullRequestStatus status = forge.statusOf(branches);
      Optional<MergeStopCause> forgeStop = Optional.ofNullable(FORGE_STOPS.get(status.readiness()));
      forgeStop.ifPresent(cause -> stop(merge, proposal, cause, status.words()));
      if (status.readiness() == MergeReadiness.READY) {
         merged(merge, proposal, forge.merge(branches, status));
      }
   }

   private void merged(AutomaticMerge merge, Proposal proposal, ForgeMergeResult result) {
      if (result.outcome() == ForgeMergeOutcome.MERGED) {
         merge.merge(new MergeCommit(result.words()), verdict -> proposal.journalAutomaticMerge(verdict, clock.now(),
               decided -> journal.record(merge.teamSpaceId(), decided)));
         merges.save(merge);
      }
      if (result.outcome() == ForgeMergeOutcome.REFUSED) {
         stop(merge, proposal, MergeStopCause.FORGE_REFUSED, result.words());
      }
   }

   private void stop(AutomaticMerge merge, Proposal proposal, MergeStopCause cause, String words) {
      merge.stop(cause, words, verdict -> proposal.journalAutomaticMerge(verdict, clock.now(),
            decided -> journal.record(merge.teamSpaceId(), decided)));
      merges.save(merge);
   }
}
