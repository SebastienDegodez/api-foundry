package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;

/**
 * Traces in the team space's decision journal the pull request a person opened
 * (E1.5, E1.13, PRD §11 Audit).
 */
public final class PullRequestTrace {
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

   void trace(Proposal proposal, OpenPullRequest command, OpenedPullRequest opened) {
   }
}
