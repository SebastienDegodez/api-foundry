package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.query.TrafficFlowBindings.ApiCorrespondenceView;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.BoundFlowView;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.CorrespondenceView;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.UnmatchedFlowView;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.ApiCorrespondences;
import io.github.qa.foundry.domain.design.CorrespondenceTable;
import io.github.qa.foundry.domain.design.FlowBinding;
import io.github.qa.foundry.domain.design.FlowName;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Handles {@link BindTrafficFlows} (E2.4, §14): the exchanges the team space
 * keeps ({@code ListObservedExchanges}), grouped by their service in the order
 * they first appeared, each flow bound by the {@link TrafficFlows} of the team
 * space or listed unmatched, at most {@value TrafficFlowBindings#LISTED}, the
 * host of its first exchange beside. An exchange without a service belongs to
 * no flow. Observed names are compared as text, never run as a pattern. Reads
 * only.
 */
public final class BindTrafficFlowsHandler {
   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;

   public BindTrafficFlowsHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
   }

   public TrafficFlowBindings handle(BindTrafficFlows query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      TeamRestContracts.Read read = flows.contracts(teamSpaceId);
      CorrespondenceTable table = flows.table(teamSpaceId, read);
      Map<String, List<ObservedExchange>> byService = new LinkedHashMap<>();
      observedExchanges.handle(new ListObservedExchanges(teamSpaceId)).forEach(exchange -> exchange.service()
            .ifPresent(service -> byService.computeIfAbsent(service, first -> new ArrayList<>()).add(exchange)));
      Map<ApiIdentity, List<BoundFlowView>> bound = new LinkedHashMap<>();
      List<UnmatchedFlowView> unmatched = new ArrayList<>();
      byService.forEach((service, exchanges) -> table.bind(new FlowName(service)).ifPresentOrElse(
            binding -> bound.computeIfAbsent(binding.api(), api -> new ArrayList<>())
                  .add(bound(service, binding, exchanges)),
            () -> unmatched.add(new UnmatchedFlowView(service, exchanges.getFirst().host(), exchanges.size()))));
      return new TrafficFlowBindings(
            table.stream().map(api -> view(api, bound.getOrDefault(api.api(), List.of()))).toList(),
            unmatched.stream().limit(TrafficFlowBindings.LISTED).toList(),
            Math.max(0, unmatched.size() - TrafficFlowBindings.LISTED), read.unreached());
   }

   private static BoundFlowView bound(String service, FlowBinding binding, List<ObservedExchange> exchanges) {
      return new BoundFlowView(service, binding.rule().identifier(), exchanges.size());
   }

   private static ApiCorrespondenceView view(ApiCorrespondences api, List<BoundFlowView> bound) {
      return new ApiCorrespondenceView(api.api().name().value(), api.api().version().value(),
            api.correspondences().stream()
                  .map(correspondence -> new CorrespondenceView(correspondence.rule().identifier(),
                        correspondence.name().key()))
                  .toList(),
            bound);
   }
}
