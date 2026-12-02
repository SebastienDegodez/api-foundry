package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalRepository;

/** Handles {@link ReportScenarioTraces}. */
public final class ReportScenarioTracesHandler {
   private final ProposalRepository proposals;

   public ReportScenarioTracesHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public ScenarioTraceReport handle(ReportScenarioTraces query) {
      return new ScenarioTraceReport(0, 0);
   }
}
