package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.DecisionClock;
import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.domain.proposal.AcceptanceRule;
import io.github.qa.foundry.domain.proposal.CheckOutcome;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/**
 * Handles {@link AcceptAutomatically} (E4.3, E1.13): only for a team space
 * whose {@code config.yaml} allows it with a valid threshold (deny by default),
 * and only when the checks of E1.10 find nothing, neither failed nor flagged,
 * on what the proposal would let out, so never with a secret. The proposal
 * accepts the items the rule accepts, each acceptance is appended to the team
 * space's journal in the name of the rule, then the proposal is committed: an
 * acceptance the journal could not keep is never committed (PRD §11 Audit).
 * Nothing is written to any repository.
 */
public final class AcceptAutomaticallyHandler {
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DecisionJournal journal;
   private final DecisionClock clock;
   private final DeliveryGate gate;
   private final TeamAcceptanceRules rules;

   public AcceptAutomaticallyHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DecisionJournal journal,
         DecisionClock clock, DeliveryGate gate, TeamAcceptanceRules rules) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.journal = journal;
      this.clock = clock;
      this.gate = gate;
      this.rules = rules;
   }

   public void handle(AcceptAutomatically command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      rules.of(command.teamSpaceId()).rule().filter(rule -> checked(proposal, command))
            .ifPresent(rule -> accept(proposal, rule, command));
   }

   private boolean checked(Proposal proposal, AcceptAutomatically command) {
      return gate.check(proposal, command.teamSpaceId()).results().stream()
            .allMatch(result -> result.outcome() == CheckOutcome.PASSED);
   }

   private void accept(Proposal proposal, AcceptanceRule rule, AcceptAutomatically command) {
      List<ProposalItemDecided> accepted = proposal.acceptAutomatically(rule, clock.now());
      accepted.forEach(decided -> journal.record(command.teamSpaceId(), decided));
      unitOfWork.commit(proposal);
   }
}
