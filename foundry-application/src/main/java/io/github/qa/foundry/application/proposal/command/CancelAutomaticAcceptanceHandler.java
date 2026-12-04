package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.domain.proposal.AutomaticAcceptanceNotFound;
import io.github.qa.foundry.domain.proposal.CancelledAcceptance;
import io.github.qa.foundry.domain.proposal.DecidedItem;
import io.github.qa.foundry.domain.proposal.DecisionStamp;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.VerdictKind;
import java.util.Optional;

/**
 * Handles {@link CancelAutomaticAcceptance} (E4.3, PRD §11 Audit): the proposal
 * cancels the automatic acceptance of the item, the cancellation is appended to
 * the team space's journal with the person who cancelled, then the withdrawal
 * proposal, when the proposal was already approved, and the proposal are
 * committed. A cancellation the journal already holds is refused with
 * {@link AutomaticAcceptanceNotFound}, so one acceptance is never withdrawn
 * twice. Nothing is written to any repository: a person delivers the
 * withdrawal.
 *
 * @see CancelAutomaticAcceptance
 */
public final class CancelAutomaticAcceptanceHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DecisionJournal journal;
   private final DecisionClock clock;
   private final RejectionFilter filter;

   public CancelAutomaticAcceptanceHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, RejectionFilter filter) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.journal = journal;
      this.clock = clock;
      this.filter = filter;
   }

   /** @return the withdrawal proposal, when the proposal was already approved */
   public Optional<ProposalId> handle(CancelAutomaticAcceptance command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      requireNotCancelled(command);
      CancelledAcceptance cancelled = proposal.cancelAutomaticAcceptance(command.key(),
            new DecisionStamp(command.reviewer(), clock.now()), command.withdrawalId(), filter);
      journal.record(command.teamSpaceId(), cancelled.decided());
      cancelled.withdrawal().ifPresent(unitOfWork::commit);
      unitOfWork.commit(proposal);
      return cancelled.withdrawal().map(withdrawal -> command.withdrawalId());
   }

   private void requireNotCancelled(CancelAutomaticAcceptance command) {
      DecidedItem item = new DecidedItem(command.proposalId(), command.key());
      if (journal.decisions(command.teamSpaceId()).stream().anyMatch(decided -> decided.item().equals(item)
            && decided.ruling().verdict().decision() == VerdictKind.ACCEPTANCE_CANCELLED)) {
         throw new AutomaticAcceptanceNotFound(command.key());
      }
   }
}
