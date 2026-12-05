package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.AutomaticAcceptanceNotFound;
import io.github.qa.foundry.domain.proposal.CancelledAcceptance;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import java.util.Optional;

/**
 * Handles {@link CancelAutomaticAcceptance} (E4.3, PRD §11 Audit): the proposal
 * appends the cancellation to the team space's journal with the person who
 * cancelled, then cancels the automatic acceptance of the item, under its lock;
 * then the withdrawal proposal, when the proposal was already approved, and the
 * proposal are committed, under the lock the automatic merge of the same
 * proposal takes too, so neither interleaves with the other. An item already
 * withdrawn is refused with {@link AutomaticAcceptanceNotFound}, so one
 * acceptance is never withdrawn twice. Nothing is written to any repository: a
 * person delivers the withdrawal.
 *
 * @see CancelAutomaticAcceptance
 */
public final class CancelAutomaticAcceptanceHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DecisionJournal journal;
   private final DecisionClock clock;
   private final RejectionFilter filter;
   private final ProposalLocks locks;

   public CancelAutomaticAcceptanceHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, RejectionFilter filter) {
      this(proposals, unitOfWork, journal, clock, filter, new ProposalLocks());
   }

   /**
    * A cancellation that waits for the automatic merge of the same proposal, which
    * shares these locks, and that merge for it (E4.3).
    */
   public CancelAutomaticAcceptanceHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, RejectionFilter filter, ProposalLocks locks) {
      this.locks = locks;
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.journal = journal;
      this.clock = clock;
      this.filter = filter;
   }

   /** @return the withdrawal proposal, when the proposal was already approved */
   public Optional<ProposalId> handle(CancelAutomaticAcceptance command) {
      return locks.under(command.proposalId(), command.teamSpaceId(), () -> cancel(command));
   }

   private Optional<ProposalId> cancel(CancelAutomaticAcceptance command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      CancelledAcceptance cancelled = proposal.cancelAutomaticAcceptance(command.key(),
            new DecisionStamp(command.reviewer(), clock.now()), command.withdrawalId(), filter,
            decided -> journal.record(command.teamSpaceId(), decided));
      cancelled.withdrawal().ifPresent(unitOfWork::commit);
      unitOfWork.commit(proposal);
      return cancelled.withdrawal().map(withdrawal -> command.withdrawalId());
   }
}
