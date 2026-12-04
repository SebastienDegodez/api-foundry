package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.CorrespondenceTable;
import io.github.qa.foundry.domain.design.FlowBinding;
import io.github.qa.foundry.domain.design.FlowName;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.ObservedBody;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedInput;
import io.github.qa.foundry.domain.design.ObservedRequest;
import io.github.qa.foundry.domain.design.ObservedResponse;
import io.github.qa.foundry.domain.design.PathDecisions;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Test design's side of the Customer/Supplier relationship with Traffic
 * observation (E2.3, E2.4): the contracts of a team space
 * ({@code ListTeamContracts}), the exchanges it keeps, read through
 * {@code ListObservedExchanges}, each with the API its flow is bound to
 * ({@link TrafficFlows}), and the path decisions of its people (E2.12). The
 * calls of a flow bound to an API reach that API only; those of an unmatched
 * flow, or without a service, every API. Reads only.
 */
final class TrafficCalls {
   private static final String CONTENT_TYPE = "content-type";
   private static final MediaType JSON = new MediaType("application/json");

   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;
   private final PathDecisionJournal pathDecisions;

   TrafficCalls(TrafficFlows flows, ListObservedExchangesHandler observedExchanges, PathDecisionJournal pathDecisions) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
      this.pathDecisions = pathDecisions;
   }

   /** What the team space observed, read once. */
   Observed of(TeamSpaceId teamSpaceId) {
      TeamRestContracts.Read read = flows.contracts(teamSpaceId);
      CorrespondenceTable table = flows.table(teamSpaceId, read);
      Map<String, Optional<ApiIdentity>> bindings = new HashMap<>();
      List<FlowExchange> exchanges = observedExchanges
            .handle(
                  new ListObservedExchanges(teamSpaceId))
            .stream().map(exchange -> new FlowExchange(exchange.service().flatMap(service -> bindings
                  .computeIfAbsent(service, name -> table.bind(new FlowName(name)).map(FlowBinding::api))), exchange))
            .toList();
      PathDecisions decisions = new PathDecisions(
            pathDecisions.decisions(teamSpaceId).stream().map(PathPatternDecided::decision).toList());
      return new Observed(read, exchanges, decisions);
   }

   /** One exchange as Test design reads it: its request and its response. */
   static ObservedCall call(ObservedExchange exchange) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget(exchange.method(), exchange.path()),
                  new ObservedInput(exchange.query().orElse(""),
                        body(exchange.requestBody(), exchange.requestHeaders()))),
            new ObservedResponse(String.valueOf(exchange.status()),
                  body(exchange.responseBody(), exchange.responseHeaders())));
   }

   private static Optional<ObservedBody> body(Optional<String> content, Map<String, String> headers) {
      MediaType type = Optional.ofNullable(headers.get(CONTENT_TYPE)).map(header -> header.split(";", 2)[0].strip())
            .filter(name -> !name.isEmpty()).map(MediaType::new).orElse(JSON);
      return content.map(text -> new ObservedBody(text, type));
   }

   /**
    * One exchange and the API its flow is bound to, none when unmatched or
    * unnamed.
    */
   record FlowExchange(Optional<ApiIdentity> api, ObservedExchange exchange) {
   }

   /**
    * The contracts read, the exchanges with their binding and the path decisions.
    */
   record Observed(TeamRestContracts.Read read, List<FlowExchange> exchanges, PathDecisions decisions) {
      /**
       * The exchanges an API may take, in arrival order: those of the flows bound to
       * it, and those of unmatched flows and unnamed exchanges, matched later by
       * their path (E2.4).
       */
      Stream<ObservedExchange> forApi(ApiIdentity api) {
         return exchanges.stream().filter(exchange -> exchange.api().map(api::equals).orElse(true))
               .map(FlowExchange::exchange);
      }
   }
}
