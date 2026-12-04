package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ApiDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.DeclaredView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.DivergenceView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.OperationDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.RuleView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ValueView;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallTrail;
import io.github.qa.foundry.domain.design.ComparedCall;
import io.github.qa.foundry.domain.design.ComparedCalls;
import io.github.qa.foundry.domain.design.ContractDivergences;
import io.github.qa.foundry.domain.design.DeclaredField;
import io.github.qa.foundry.domain.design.DivergenceKey;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.DivergenceTally;
import io.github.qa.foundry.domain.design.DivergentOperation;
import io.github.qa.foundry.domain.design.ListedDivergence;
import io.github.qa.foundry.domain.design.OperationTally;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.Set;

/**
 * Handles {@link ListFieldDivergences} (E2.9, E2.10, E2.11): each contract the
 * team space owns or shares (§11 Isolation, API ownership rule), an API in both
 * sources being one, its repository's first, compared field by field with the
 * calls {@link TrafficCalls} gives it, those of the flows bound to it and those
 * of unmatched or unnamed flows its paths match (E2.4, E2.12). Another team's
 * API is never listed; a contract Foundry cannot read, or whose comparison
 * fails, is left out. Computed when read, from the traffic kept: no score, no
 * verdict (principle 7).
 */
public final class ListFieldDivergencesHandler {
   private static final List<RuleView> RULES = Arrays.stream(DivergenceRule.values())
         .map(rule -> new RuleView(rule.identifier(), rule.impact().identifier(), rule.level().identifier())).toList();

   private final TrafficCalls calls;

   public ListFieldDivergencesHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
      this.calls = new TrafficCalls(flows, observedExchanges, pathDecisions);
   }

   public FieldDivergenceList handle(ListFieldDivergences query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      TrafficCalls.Observed observed = calls.of(teamSpaceId);
      Set<ApiIdentity> compared = new HashSet<>();
      List<ApiDivergences> apis = new ArrayList<>();
      observed.read().contracts().stream().filter(contract -> contract.owner().admits(teamSpaceId))
            .filter(contract -> compared.add(contract.contract().api()))
            .flatMap(contract -> divergences(contract, observed).stream()).forEach(apis::add);
      return new FieldDivergenceList(DivergenceRule.ALGORITHM.text(), RULES, apis, observed.read().unreached());
   }

   private static Optional<ApiDivergences> divergences(TeamRestContracts.ReadContract contract,
         TrafficCalls.Observed observed) {
      ApiIdentity api = contract.contract().api();
      try {
         ContractDivergences divergences = new ComparedCalls(
               observed.forApi(api).map(ListFieldDivergencesHandler::compared).toList())
               .compare(contract.contract(), observed.decisions());
         return Optional.of(divergences.operations()).filter(operations -> !operations.isEmpty())
               .map(operations -> new ApiDivergences(api.name().value(), api.version().value(), contract.source(),
                     contract.document().name(),
                     operations.stream().map(ListFieldDivergencesHandler::operation).toList()));
      } catch (RuntimeException failed) {
         return Optional.empty();
      }
   }

   private static ComparedCall compared(ObservedExchange exchange) {
      return new ComparedCall(TrafficCalls.call(exchange), new CallTrail(exchange.traceId(), exchange.responseHeaders()
            .keySet().stream().map(name -> name.toLowerCase(Locale.ROOT)).distinct().sorted().toList()));
   }

   private static OperationDivergences operation(DivergentOperation operation) {
      OperationTally tally = operation.tally();
      return new OperationDivergences(operation.operation().value(), tally.calls(), tally.impact().identifier(),
            tally.divergences().stream().map(divergence -> view(divergence, tally.of(divergence))).toList(),
            tally.unlisted(), tally.unreadCalls(), tally.unnamedFields());
   }

   private static DivergenceView view(ListedDivergence divergence, int of) {
      DivergenceKey key = divergence.key();
      DivergenceRule rule = key.rule();
      DivergenceTally tally = divergence.tally();
      return new DivergenceView(key.place().part(), key.place().field().location().identifier(),
            key.place().field().path(), rule.identifier(), rule.impact().identifier(), rule.level().identifier(),
            tally.calls(), of, tally.declared().map(ListFieldDivergencesHandler::declared),
            tally.values().stream().map(value -> new ValueView(value.value(), value.calls())).toList(),
            tally.otherValues(), tally.withheldValues(), tally.evidence(), tally.unlistedEvidence());
   }

   private static DeclaredView declared(DeclaredField field) {
      return new DeclaredView(field.required(), field.type(), field.format(), field.enumeration());
   }
}
