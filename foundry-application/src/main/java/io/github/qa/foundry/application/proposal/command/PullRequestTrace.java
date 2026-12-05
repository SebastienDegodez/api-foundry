package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.DecidedItem;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.Ruling;
import io.github.qa.foundry.domain.proposal.Verdict;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;

/**
 * Traces in the team space's decision journal the pull request a person opened
 * (E1.5, E1.13, PRD §11 Audit).
 */
public final class PullRequestTrace {
   /** The journal's proposal of the pull requests that belong to none. */
   private static final ProposalId CHANGES = new ProposalId("contract-changes");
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
    * Journals the opening for every item of the frozen snapshot, in the name of
    * the person who opened it, the pull request's address as reason; an entry the
    * journal could not keep is logged, the opening stands.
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

   /**
    * Journals the opening of a pull request that belongs to no proposal, a
    * correction or an update of one contract file, in the name of the person who
    * opened it, its address as reason: the journal then lists it with the pull
    * requests of the proposals (E1.13, PRD §19 Vue d'ensemble, zone 8). An entry
    * the journal could not keep is logged, the opening stands.
    */
   void traceChange(TeamSpaceId teamSpaceId, Reviewer author, String kind, String file, OpenedPullRequest opened) {
      Ruling ruling = new Ruling(Verdict.pullRequestOpened(new DecisionReason(opened.address().toString())),
            new DecisionStamp(author, clock.now()));
      try {
         journal.record(teamSpaceId, new ProposalItemDecided(
               new DecidedItem(CHANGES, new ReviewItemKey(new OperationKey(kind), new ItemName(file))), ruling));
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "The pull request of {0} opened; the journal could not keep it: {1}",
               Printable.of(file), Printable.of(failed.getMessage()));
      }
   }
}
