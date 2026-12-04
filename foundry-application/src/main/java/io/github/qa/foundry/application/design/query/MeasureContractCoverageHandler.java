package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ContractCoverage.ApiCoverage;
import io.github.qa.foundry.application.design.query.ContractCoverage.OmittedView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedOperationView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedParameterView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UnobservedView;
import io.github.qa.foundry.application.traffic.api.CredentialParameters;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindow;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import io.github.qa.foundry.domain.design.CallAttachment;
import io.github.qa.foundry.domain.design.CorrespondenceTable;
import io.github.qa.foundry.domain.design.CoverageCall;
import io.github.qa.foundry.domain.design.CoverageCalls;
import io.github.qa.foundry.domain.design.CoverageReading;
import io.github.qa.foundry.domain.design.CoverageReport;
import io.github.qa.foundry.domain.design.DecidedPattern;
import io.github.qa.foundry.domain.design.FlowBinding;
import io.github.qa.foundry.domain.design.FlowName;
import io.github.qa.foundry.domain.design.HiddenParameters;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedPath;
import io.github.qa.foundry.domain.design.PathDecisions;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.design.PathReading;
import io.github.qa.foundry.domain.design.TrafficCoverage;
import io.github.qa.foundry.domain.design.UndocumentedOperation;
import io.github.qa.foundry.domain.design.UndocumentedParameter;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.function.Function;
import java.util.function.Supplier;

/**
 * Handles {@link MeasureContractCoverage} (E2.18, E2.10): each contract the
 * team space owns or shares (§11 Isolation, API ownership rule), an API in both
 * sources being one, its repository's first, measured by
 * {@link TrafficCoverage} against the calls it may take: those of the flows a
 * rule binds to it ({@link TrafficFlows}, E2.4), and those of unmatched or
 * unnamed flows, which count only for the operations their path matches. The
 * pattern of an undocumented path is the one the Sources screen shows
 * ({@link PathPatterns}, E2.8, E2.12), computed once and only when a bound call
 * matches no operation. The window is the team's retention, as Traffic
 * observation publishes it. Another team's API is never measured; a contract
 * whose measure fails is left out. Computed when read: nothing is written, no
 * alert is raised.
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
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      TeamRestContracts.Read read = flows.contracts(teamSpaceId);
      CorrespondenceTable table = flows.table(teamSpaceId, read);
      Map<String, Optional<ApiIdentity>> bindings = new HashMap<>();
      List<FlowCall> calls = observedExchanges.handle(new ListObservedExchanges(teamSpaceId)).stream()
            .map(exchange -> new FlowCall(
                  exchange.service()
                        .flatMap(service -> bindings.computeIfAbsent(service,
                              name -> table.bind(new FlowName(name)).map(FlowBinding::api))),
                  TrafficCandidates.call(exchange)))
            .toList();
      CoverageReading reading = new CoverageReading(
            new PathReading(
                  new PathDecisions(
                        pathDecisions.decisions(teamSpaceId).stream().map(PathPatternDecided::decision).toList()),
                  new LazyPatterns(() -> patterns.decided(teamSpaceId))),
            new HiddenParameters(CredentialParameters.names()));
      Set<ApiIdentity> measured = new HashSet<>();
      List<ApiCoverage> apis = read.contracts().stream().filter(contract -> contract.owner().admits(teamSpaceId))
            .filter(contract -> measured.add(contract.contract().api()))
            .flatMap(contract -> coverage(contract, calls, reading).stream()).toList();
      return new ContractCoverage(window.handle(new RetrieveObservationWindow(teamSpaceId)).days(), apis,
            read.unreached());
   }

   private static Optional<ApiCoverage> coverage(TeamRestContracts.ReadContract contract, List<FlowCall> calls,
         CoverageReading reading) {
      ApiIdentity api = contract.contract().api();
      try {
         CoverageReport report = new TrafficCoverage(contract.contract(), reading)
               .measure(
                     new CoverageCalls(
                           calls.stream().filter(call -> call.api().map(api::equals).orElse(true))
                                 .map(call -> new CoverageCall(call.call(),
                                       call.api().isPresent() ? CallAttachment.BOUND : CallAttachment.UNBOUND))
                                 .toList()));
         return Optional.of(view(api, contract.source(), report));
      } catch (RuntimeException failed) {
         return Optional.empty();
      }
   }

   private static ApiCoverage view(ApiIdentity api, String source, CoverageReport report) {
      return new ApiCoverage(api.name().value(), api.version().value(), source,
            report.findings().operations().unobserved().stream()
                  .map(operation -> new UnobservedView(operation.value(), ContractCoverage.NOT_REPORTED)).toList(),
            report.findings().operations().undocumented().stream().map(MeasureContractCoverageHandler::view).toList(),
            report.findings().parameters().stream().map(MeasureContractCoverageHandler::view).toList(),
            report.omissions().made().entrySet().stream()
                  .map(omission -> new OmittedView(omission.getKey().code(), omission.getValue())).toList());
   }

   private static UndocumentedOperationView view(UndocumentedOperation undocumented) {
      return new UndocumentedOperationView(undocumented.operation().operation().method(),
            undocumented.operation().operation().pattern().text(),
            undocumented.operation().status().name().toLowerCase(Locale.ROOT),
            undocumented.operation().operation().pattern().namedSegments().stream()
                  .map(segment -> segment.name().value()).toList(),
            undocumented.calls(), ContractCoverage.PROPOSE_ADDITION);
   }

   private static UndocumentedParameterView view(UndocumentedParameter parameter) {
      return new UndocumentedParameterView(parameter.key().operation().value(), parameter.key().name(),
            parameter.presence().present(), parameter.presence().of());
   }

   /**
    * One call and the API its flow is bound to, none when unmatched or unnamed.
    */
   private record FlowCall(Optional<ApiIdentity> api, ObservedCall call) {
   }

   /**
    * The pattern of each path, computed on its first use only: a team space whose
    * calls all match its contracts never reads them a second time.
    */
   private static final class LazyPatterns implements Function<ObservedPath, DecidedPattern> {
      private final Supplier<Function<ObservedPath, DecidedPattern>> source;
      private Function<ObservedPath, DecidedPattern> decided;

      LazyPatterns(Supplier<Function<ObservedPath, DecidedPattern>> source) {
         this.source = source;
      }

      @Override
      public DecidedPattern apply(ObservedPath path) {
         if (decided == null) {
            decided = source.get();
         }
         return decided.apply(path);
      }
   }
}
