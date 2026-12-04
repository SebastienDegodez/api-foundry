package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedCalls;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.Map;

/**
 * Test design's side of the Customer/Supplier relationship with Traffic
 * observation (E2.3): the exchanges a team space keeps, read through
 * {@code ListObservedExchanges} and translated into Test design's own
 * {@code ObservedCall} values, become the candidate examples of each contract
 * of the team space ({@code ListTeamContracts}) whose operations they match,
 * whichever team owns it: every team sees every API (API ownership rule). The
 * calls of a flow bound to an API ({@link TrafficFlows}, E2.4) reach that API
 * only; those of an unmatched flow, or without a service, every API their path
 * matches. An API its repository holds is read from there first; a contract
 * Foundry cannot read is left out. Reads only.
 */
public final class TrafficCandidates {
   private final TrafficCalls calls;

   public TrafficCandidates(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
      this.calls = new TrafficCalls(flows, observedExchanges, pathDecisions);
   }

   /**
    * The candidates of every API of the team space that some exchange matches, in
    * the order of its contracts, and the sources that did not answer. A path a
    * person kept fixed matches only an operation of that exact path (E2.12).
    */
   public TrafficCandidateList of(TeamSpaceId teamSpaceId) {
      TrafficCalls.Observed observed = calls.of(teamSpaceId);
      Map<ApiIdentity, ApiTrafficCandidates> byApi = new LinkedHashMap<>();
      observed.read().contracts().stream()
            .map(contract -> new ApiTrafficCandidates(contract.contract().api(), contract.source(), contract.owner(),
                  contract.document(),
                  new ObservedCalls(observed.forApi(contract.contract().api()).map(TrafficCalls::call).toList())
                        .casesFor(contract.contract(), observed.decisions())))
            .forEach(candidates -> byApi.putIfAbsent(candidates.api(), candidates));
      return new TrafficCandidateList(
            byApi.values().stream().filter(candidates -> candidates.examples().stream().findAny().isPresent()).toList(),
            observed.read().unreached());
   }

   /**
    * The exchange as Test design reads it: its target, its query, its bodies with
    * the media type of their {@code content-type} header, JSON when none.
    */
   public static ObservedCall call(ObservedExchange exchange) {
      return TrafficCalls.call(exchange);
   }
}
