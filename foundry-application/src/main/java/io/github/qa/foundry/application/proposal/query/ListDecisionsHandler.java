package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ListDecisions}: the decisions the team space's journal holds,
 * of the given proposal only when one is given, most recent first, each with
 * the delivery of its proposal once approved (E1.13). It reads the journal, not
 * the proposal: a proposal with no decision, or one Foundry no longer holds,
 * has no entry (PRD §11 Audit).
 */
public final class ListDecisionsHandler {
   private final DecisionJournal journal;
   private final ProposalRepository proposals;

   public ListDecisionsHandler(DecisionJournal journal, ProposalRepository proposals) {
      this.journal = journal;
      this.proposals = proposals;
   }

   public DecisionHistory handle(ListDecisions query) {
      return new DecisionHistory(journal.decisions(query.teamSpaceId()).stream()
            .filter(decided -> query.proposalId().map(decided.item().proposalId()::equals).orElse(true))
            .map(decided -> entry(query, decided)).toList().reversed());
   }

   private DecisionEntry entry(ListDecisions query, ProposalItemDecided decided) {
      return DecisionEntry.of(decided,
            proposals.find(decided.item().proposalId(), query.teamSpaceId()).flatMap(Proposal::delivery));
   }
}
