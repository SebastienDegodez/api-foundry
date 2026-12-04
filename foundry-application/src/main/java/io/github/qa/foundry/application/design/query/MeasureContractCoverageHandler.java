package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import java.util.List;

/**
 * Handles {@link MeasureContractCoverage} (E2.18, E2.10).
 */
public final class MeasureContractCoverageHandler {
   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;
   private final PathPatterns patterns;
   private final PathDecisionJournal pathDecisions;
   private final RetrieveObservationWindowHandler window;

   public MeasureContractCoverageHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathPatterns patterns, PathDecisionJournal pathDecisions, RetrieveObservationWindowHandler window) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
      this.patterns = patterns;
      this.pathDecisions = pathDecisions;
      this.window = window;
   }

   public ContractCoverage handle(MeasureContractCoverage query) {
      return new ContractCoverage(0, List.of(), List.of());
   }
}
