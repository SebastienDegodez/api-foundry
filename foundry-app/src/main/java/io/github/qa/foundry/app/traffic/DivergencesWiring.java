package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the field divergences (E2.9, E2.11): Test design's
 * comparison wired to the exchanges Traffic observation publishes, the binding
 * of each flow and the decided path patterns.
 */
@Singleton
public class DivergencesWiring {
   @Produces
   @Singleton
   ListFieldDivergencesHandler listFieldDivergences(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
      return new ListFieldDivergencesHandler(flows, observedExchanges, pathDecisions);
   }
}
