package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ReportScenarioTraces}: the scenarios of the proposal's items
 * and those its producer reports nothing links, and among them the ones an item
 * that would leave traces; or {@link ProposalNotFound}. Nothing is stored, no
 * event is raised.
 */
public final class ReportScenarioTracesHandler {
   private final ProposalRepository proposals;

   public ReportScenarioTracesHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public ScenarioTraceReport handle(ReportScenarioTraces query) {
      ScenarioTraces traces = new ScenarioTraces();
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).describeTo(traces);
      return traces.report();
   }
}
