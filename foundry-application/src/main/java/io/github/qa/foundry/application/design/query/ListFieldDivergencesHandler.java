package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import java.util.List;

/**
 * Handles {@link ListFieldDivergences}. Not built yet.
 */
public final class ListFieldDivergencesHandler {
   public ListFieldDivergencesHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
   }

   public FieldDivergenceList handle(ListFieldDivergences query) {
      return new FieldDivergenceList("", List.of(), List.of(), List.of());
   }
}
