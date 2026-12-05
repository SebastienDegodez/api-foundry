package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ContractCoverage.ApiCoverage;
import io.github.qa.foundry.application.design.query.ContractCoverage.OmittedView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedOperationView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedParameterView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UnobservedView;
import io.github.qa.foundry.application.traffic.api.CredentialParameters;
import io.github.qa.foundry.application.traffic.api.ObservationWindow;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindow;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import io.github.qa.foundry.domain.design.CallAttachment;
import io.github.qa.foundry.domain.design.CoverageCall;
import io.github.qa.foundry.domain.design.CoverageCalls;
import io.github.qa.foundry.domain.design.CoverageReading;
import io.github.qa.foundry.domain.design.CoverageReport;
import io.github.qa.foundry.domain.design.DecidedPattern;
import io.github.qa.foundry.domain.design.HiddenParameters;
import io.github.qa.foundry.domain.design.ObservedPath;
import io.github.qa.foundry.domain.design.PathReading;
import io.github.qa.foundry.domain.design.TrafficCoverage;
import io.github.qa.foundry.domain.design.UndocumentedOperation;
import io.github.qa.foundry.domain.design.UndocumentedParameter;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.function.Function;
import java.util.function.Supplier;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * Handles {@link MeasureContractCoverage} (E2.18, E2.10): each contract the
 * team space owns or shares (§11 Isolation, API ownership rule), an API in both
 * sources being one, its repository's first, measured by
 * {@link TrafficCoverage} against the calls it may take, as
 * {@link TrafficCalls} reads them for the field divergences too: those of the
 * flows a rule binds to it ({@link TrafficFlows}, E2.4), and those of unmatched
 * or unnamed flows, which count only for the operations their path matches. The
 * pattern of an undocumented path is the one the Sources screen shows
 * ({@link PathPatterns}, E2.8, E2.12), computed once and only when a bound call
 * matches no operation. The query parameters a contract declares as API keys
 * ({@link ContractServers}, E2.17) carry a credential: never listed, as Traffic
 * observation's. The window is what Traffic observation kept complete, at most
 * the team's retention. Another team's API is never measured; a contract whose
 * measure fails is listed with the omission {@code unmeasured} and nothing
 * else. At most {@link ContractCoverage#MOST_APIS} contracts are measured, in
 * the order they are read, the others counted. Computed when read: nothing is
 * written, no alert is raised.
 */
public final class MeasureContractCoverageHandler {
   private static final String OK = "200";

   private final TrafficCalls traffic;
   private final PathPatterns patterns;
   private final RetrieveObservationWindowHandler window;
   private final ContractServers servers;

   public MeasureContractCoverageHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathPatterns patterns, PathDecisionJournal pathDecisions, RetrieveObservationWindowHandler window,
         ContractServers servers) {
      this.traffic = new TrafficCalls(flows, observedExchanges, pathDecisions);
      this.patterns = patterns;
      this.window = window;
      this.servers = servers;
   }

   public ContractCoverage handle(MeasureContractCoverage query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      TrafficCalls.Observed observed = traffic.of(teamSpaceId);
      PathReading paths = new PathReading(observed.decisions(), new LazyPatterns(() -> patterns.decided(teamSpaceId)));
      Set<ApiIdentity> measured = new HashSet<>();
      List<TeamRestContracts.ReadContract> admitted = observed.read().contracts().stream()
            .filter(contract -> contract.owner().admits(teamSpaceId))
            .filter(contract -> query.only().map(contract.contract().api()::equals).orElse(true))
            .filter(contract -> measured.add(contract.contract().api())).toList();
      List<ApiCoverage> apis = admitted.stream().limit(ContractCoverage.MOST_APIS)
            .map(contract -> coverage(contract, observed, paths)).toList();
      ObservationWindow kept = window.handle(new RetrieveObservationWindow(teamSpaceId));
      return new ContractCoverage(kept.days(), kept.hours(), apis, admitted.size() - apis.size(),
            observed.read().unreached());
   }

   private ApiCoverage coverage(TeamRestContracts.ReadContract contract, TrafficCalls.Observed observed,
         PathReading paths) {
      ApiIdentity api = contract.contract().api();
      try {
         CoverageReport report = new TrafficCoverage(contract.contract(),
               new CoverageReading(paths, new HiddenParameters(hidden(contract))))
               .measure(new CoverageCalls(
                     observed.exchanges().stream().filter(exchange -> exchange.api().map(api::equals).orElse(true))
                           .map(exchange -> new CoverageCall(TrafficCalls.call(exchange.exchange()),
                                 exchange.api().isPresent() ? CallAttachment.BOUND : CallAttachment.UNBOUND))
                           .toList()));
         return view(api, contract.source(), report);
      } catch (RuntimeException failed) {
         return new ApiCoverage(api.name().value(), api.version().value(), contract.source(), 0, List.of(), List.of(),
               List.of(), List.of(new OmittedView(ContractCoverage.UNMEASURED, 1)));
      }
   }

   /**
    * The names that always carry a credential and those the contract declares as
    * API keys.
    */
   private Set<String> hidden(TeamRestContracts.ReadContract contract) {
      return Stream.concat(CredentialParameters.names().stream(), servers.queryKeysOf(contract.document()).stream())
            .collect(Collectors.toSet());
   }

   private static ApiCoverage view(ApiIdentity api, String source, CoverageReport report) {
      return new ApiCoverage(api.name().value(), api.version().value(), source, report.calls(),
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
            undocumented.calls(), undocumented.statuses().mostFrequent().orElse(OK), ContractCoverage.PROPOSE_ADDITION);
   }

   private static UndocumentedParameterView view(UndocumentedParameter parameter) {
      return new UndocumentedParameterView(parameter.key().operation().value(), parameter.key().name(),
            parameter.presence().present(), parameter.presence().of());
   }

   /**
    * The pattern of each path, computed on its first use only: a team space whose
    * calls all match its contracts never reads them a second time, and one whose
    * computation failed does not run it again for each call.
    */
   private static final class LazyPatterns implements Function<ObservedPath, DecidedPattern> {
      private final Supplier<Function<ObservedPath, DecidedPattern>> source;
      private Function<ObservedPath, DecidedPattern> decided;
      private RuntimeException failed;

      LazyPatterns(Supplier<Function<ObservedPath, DecidedPattern>> source) {
         this.source = source;
      }

      @Override
      public DecidedPattern apply(ObservedPath path) {
         if (failed != null) {
            throw failed;
         }
         if (decided == null) {
            decided = computed();
         }
         return decided.apply(path);
      }

      /** Computed once: a computation that failed fails again without running. */
      private Function<ObservedPath, DecidedPattern> computed() {
         try {
            return source.get();
         } catch (RuntimeException failure) {
            failed = failure;
            throw failure;
         }
      }
   }
}
