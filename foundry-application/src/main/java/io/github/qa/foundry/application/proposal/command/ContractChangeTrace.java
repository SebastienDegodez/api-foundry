package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.domain.proposal.ChangedContract;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered.DeliveredBy;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.PullRequestAddress;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Traces in the team space's contract changes journal the pull request a person
 * opened to correct or update a contract file, in their name, with its address
 * (E1.13, PRD §11 Audit). An entry the journal could not keep is logged, the
 * opening stands.
 */
public final class ContractChangeTrace {
   private static final System.Logger LOG = System.getLogger(ContractChangeTrace.class.getName());
   private final ContractChangeJournal journal;
   private final DecisionClock clock;

   public ContractChangeTrace(ContractChangeJournal journal, DecisionClock clock) {
      this.journal = journal;
      this.clock = clock;
   }

   void trace(TeamSpaceId teamSpaceId, Reviewer author, ChangedContract changed, OpenedPullRequest opened) {
      ContractChangeDelivered delivered = new ContractChangeDelivered(changed, new DeliveredBy(
            new PullRequestAddress(opened.address().toString()), new DecisionStamp(author, clock.now())));
      try {
         journal.record(teamSpaceId, delivered);
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "The pull request of {0} opened; the journal could not keep it: {1}",
               Printable.of(changed.file().value()), Printable.of(failed.getMessage()));
      }
   }
}
