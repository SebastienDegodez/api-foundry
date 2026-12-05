package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;

/**
 * Traces in the team space's decision journal the pull request a person opened
 * (E1.5, E1.13, PRD §11 Audit).
 */
public final class PullRequestTrace {
   private static final System.Logger LOG = System.getLogger(PullRequestTrace.class.getName());
   private final DecisionJournal journal;
   private final DecisionClock clock;

   public PullRequestTrace(DecisionJournal journal, DecisionClock clock) {
      this.journal = journal;
      this.clock = clock;
   }

   /**
    * A trace that keeps nothing, for a handler whose tests are about another rule.
    */
   static PullRequestTrace untraced() {
      return new PullRequestTrace(new DecisionJournal() {
         @Override
         public void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided) {
            // kept nowhere
         }

         @Override
         public List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId) {
            return List.of();
         }
      }, Instant::now);
   }

   /**
    * Journals the opening for every item of the proposal that leaves, in the name
    * of the person who opened it, the pull request's address as reason; an entry
    * the journal could not keep is logged, the opening stands.
    */
   void trace(Proposal proposal, OpenPullRequest command, OpenedPullRequest opened) {
      Ruling ruling = new Ruling(Verdict.pullRequestOpened(new DecisionReason(opened.address().toString())),
            new DecisionStamp(command.openedBy(), clock.now()));
      try {
         proposal.journalPullRequest(ruling, decided -> journal.record(command.teamSpaceId(), decided));
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING,
               "The pull request of proposal {0} opened; the journal could not keep it: {1}",
               Printable.of(command.proposalId().value()), Printable.of(failed.getMessage()));
      }
   }
}
