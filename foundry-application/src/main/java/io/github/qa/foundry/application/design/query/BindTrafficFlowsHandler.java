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
import java.util.Optional;

/**
 * Handles {@link BindTrafficFlows} (E2.4, §14): the exchanges the team space
 * keeps ({@code ListObservedExchanges}), grouped by the key of their service
 * ({@code FlowName}: {@code Orders_Svc} and {@code orders-svc} are one flow,
 * named as first observed) in the order they first appeared, each flow bound by
 * the {@link TrafficFlows} of the team space or listed unmatched, the host of
 * its first exchange beside; at most {@value TrafficFlowBindings#LISTED}
 * unmatched flows and {@value TrafficFlowBindings#LISTED} flows per API are
 * listed, the others counted. An exchange without a service belongs to no flow.
 * Observed names are compared as text, never run as a pattern. Reads only.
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
      Map<String, Flow> byKey = new LinkedHashMap<>();
      observedExchanges.handle(new ListObservedExchanges(teamSpaceId))
            .forEach(exchange -> exchange.service().map(FlowName::new).ifPresent(name -> byKey
                  .computeIfAbsent(name.key(), key -> new Flow(name, new ArrayList<>())).exchanges().add(exchange)));
      Map<ApiIdentity, List<BoundFlowView>> bound = new LinkedHashMap<>();
      List<UnmatchedFlowView> unmatched = new ArrayList<>();
      // A source that did not answer may hold the API a line names: no line is
      // said to name an unknown API then.
      Map<String, String> unknownApis = read.unreached().isEmpty() ? flows.unknownApis(teamSpaceId, table) : Map.of();
      byKey.values()
            .forEach(flow -> table.bind(flow.name()).ifPresentOrElse(
                  binding -> bound.computeIfAbsent(binding.api(), api -> new ArrayList<>()).add(bound(flow, binding)),
                  () -> unmatched.add(new UnmatchedFlowView(flow.name().value(), flow.exchanges().getFirst().host(),
                        flow.exchanges().size(), Optional.ofNullable(unknownApis.get(flow.name().key()))))));
      return new TrafficFlowBindings(
            table.stream().map(api -> view(api, bound.getOrDefault(api.api(), List.of()))).toList(),
            unmatched.stream().limit(TrafficFlowBindings.LISTED).toList(), unlisted(unmatched), read.unreached());
   }

   private static int unlisted(List<?> flows) {
      return Math.max(0, flows.size() - TrafficFlowBindings.LISTED);
   }

   private static BoundFlowView bound(Flow flow, FlowBinding binding) {
      return new BoundFlowView(flow.name().value(), binding.rule().identifier(), flow.exchanges().size());
   }

   private static ApiCorrespondenceView view(ApiCorrespondences api, List<BoundFlowView> bound) {
      return new ApiCorrespondenceView(api.api().name().value(), api.api().version().value(),
            api.correspondences().stream()
                  .map(correspondence -> new CorrespondenceView(correspondence.rule().identifier(),
                        correspondence.name().key()))
                  .toList(),
            bound.stream().limit(TrafficFlowBindings.LISTED).toList(), unlisted(bound));
   }

   /**
    * The exchanges of one flow: the services whose names read the same key, named
    * as the first of them was observed.
    */
   private record Flow(FlowName name, List<ObservedExchange> exchanges) {
   }
}
