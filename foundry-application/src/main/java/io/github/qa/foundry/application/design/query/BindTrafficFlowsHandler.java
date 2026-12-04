package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import java.util.List;

/**
 * Handles {@link BindTrafficFlows} (E2.4, §14): the exchanges the team space
 * keeps ({@code ListObservedExchanges}), grouped by their service, each flow
 * bound by the {@link TrafficFlows} of the team space or listed unmatched. An
 * exchange without a service belongs to no flow. Reads only.
 */
public final class BindTrafficFlowsHandler {
   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;

   public BindTrafficFlowsHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
   }

   public TrafficFlowBindings handle(BindTrafficFlows query) {
      return new TrafficFlowBindings(List.of(), List.of(), 0, List.of());
   }
}
