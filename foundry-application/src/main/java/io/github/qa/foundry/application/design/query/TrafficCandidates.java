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
import io.github.qa.foundry.domain.design.ObservedCalls;
import io.github.qa.foundry.domain.design.ObservedInput;
import io.github.qa.foundry.domain.design.ObservedRequest;
import io.github.qa.foundry.domain.design.ObservedResponse;
import io.github.qa.foundry.domain.design.PathDecisions;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Test design's side of the Customer/Supplier relationship with Traffic
 * observation (E2.3): the exchanges a team space keeps, read through
 * {@code ListObservedExchanges} and translated into Test design's own
 * {@link ObservedCall} values, become the candidate examples of each contract
 * of the team space ({@code ListTeamContracts}) whose operations they match,
 * whichever team owns it: every team sees every API (API ownership rule). The
 * calls of a flow bound to an API ({@link TrafficFlows}, E2.4) reach that API
 * only; those of an unmatched flow, or without a service, every API their path
 * matches. An API its repository holds is read from there first; a contract
 * Foundry cannot read is left out. Reads only.
 */
public final class TrafficCandidates {
   private static final String CONTENT_TYPE = "content-type";
   private static final MediaType JSON = new MediaType("application/json");

   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;
   private final PathDecisionJournal pathDecisions;

   public TrafficCandidates(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
      this.pathDecisions = pathDecisions;
   }

   /**
    * The candidates of every API of the team space that some exchange matches, in
    * the order of its contracts, and the sources that did not answer. A path a
    * person kept fixed matches only an operation of that exact path (E2.12).
    */
   public TrafficCandidateList of(TeamSpaceId teamSpaceId) {
      TeamRestContracts.Read read = flows.contracts(teamSpaceId);
      CorrespondenceTable table = flows.table(teamSpaceId, read);
      Map<String, Optional<ApiIdentity>> bindings = new HashMap<>();
      List<FlowCall> calls = observedExchanges
            .handle(
                  new ListObservedExchanges(teamSpaceId))
            .stream().map(
                  exchange -> new FlowCall(
                        exchange.service()
                              .flatMap(service -> bindings.computeIfAbsent(service,
                                    name -> table.bind(new FlowName(name)).map(FlowBinding::api))),
                        call(exchange)))
            .toList();
      PathDecisions decisions = new PathDecisions(
            pathDecisions.decisions(teamSpaceId).stream().map(PathPatternDecided::decision).toList());
      Map<ApiIdentity, ApiTrafficCandidates> byApi = new LinkedHashMap<>();
      read.contracts().stream()
            .map(contract -> new ApiTrafficCandidates(contract.contract().api(), contract.source(), contract.owner(),
                  contract.document(),
                  callsFor(calls, contract.contract().api()).casesFor(contract.contract(), decisions)))
            .forEach(candidates -> byApi.putIfAbsent(candidates.api(), candidates));
      return new TrafficCandidateList(
            byApi.values().stream().filter(candidates -> candidates.examples().stream().findAny().isPresent()).toList(),
            read.unreached());
   }

   /**
    * The calls an API may take: those of the flows bound to it, and those of
    * unmatched flows and unnamed exchanges, matched by their path (E2.4).
    */
   private static ObservedCalls callsFor(List<FlowCall> calls, ApiIdentity api) {
      return new ObservedCalls(
            calls.stream().filter(call -> call.api().map(api::equals).orElse(true)).map(FlowCall::call).toList());
   }

   /**
    * One call and the API its flow is bound to, none when unmatched or unnamed.
    */
   private record FlowCall(Optional<ApiIdentity> api, ObservedCall call) {
   }

   /**
    * The exchange as Test design reads it: its target, its query, its bodies with
    * the media type of their {@code content-type} header, JSON when none.
    */
   public static ObservedCall call(ObservedExchange exchange) {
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
}
