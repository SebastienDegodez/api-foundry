package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * The coverage of one contract by the calls it may take, in both directions
 * (E2.18): the operations it documents that no call matched, the operations a
 * bound flow used that it does not document, and the query parameters its
 * operations do not declare. One pass over the calls, each distinct method and
 * path matched once (E2.3, E2.12); a call whose reading fails is counted and
 * the others go on (§11 Données). {@code OPTIONS}, and {@code HEAD} where
 * {@code GET} matches an operation, are counted, never listed: no contract
 * documents them on purpose. An operation no call matched is only listed, never
 * reported (E2.10). Pure and deterministic.
 */
public final class TrafficCoverage {
   private static final String READ = "GET";
   private static final String OPTIONS = "OPTIONS";
   private static final Set<String> IMPLICIT = Set.of("HEAD", OPTIONS);

   private final RestContract contract;
   private final CoverageReading reading;

   public TrafficCoverage(RestContract contract, CoverageReading reading) {
      this.contract = contract;
      this.reading = reading;
   }

   public CoverageReport measure(CoverageCalls calls) {
      CoverageOmissions omissions = new CoverageOmissions();
      DocumentedTally documented = new DocumentedTally(reading.hidden());
      UndocumentedTally undocumented = new UndocumentedTally();
      CallMatches matches = new CallMatches(new OperationTemplates(contract.operationKeys()), new HashMap<>());
      calls.forEach(call -> measured(call, matches, new CoverageTallies(documented, undocumented), omissions));
      CoverageFindings findings = new CoverageFindings(
            new OperationFindings(documented.unobserved(contract.operationKeys(), omissions),
                  undocumented.operations()),
            documented.parameters());
      return new CoverageReport(findings, new CoverageTotals(
            documented.calls() + undocumented.calls() + omissions.count(CoverageOmission.IMPLICIT_CALL), omissions));
   }

   private void measured(CoverageCall call, CallMatches matches, CoverageTallies tallies, CoverageOmissions omissions) {
      try {
         operation(call.call().target(), matches).ifPresentOrElse(
               operation -> tallies.documented().observe(operation, call.call(), omissions),
               () -> unmatched(call, matches, tallies.undocumented(), omissions));
      } catch (RuntimeException unreadable) {
         omissions.add(CoverageOmission.UNREAD_CALL, 1);
      }
   }

   private Optional<ContractOperation> operation(CallTarget target, CallMatches matches) {
      return matches.of(target, reading.paths().decisions()).flatMap(match -> contract.operation(match.operation()));
   }

   private void unmatched(CoverageCall call, CallMatches matches, UndocumentedTally tally,
         CoverageOmissions omissions) {
      CallTarget target = call.call().target();
      String method = target.method().toUpperCase(Locale.ROOT);
      if (implicit(method, target, matches, call.bound())) {
         omissions.add(CoverageOmission.IMPLICIT_CALL, 1);
         return;
      }
      if (!call.bound()) {
         return;
      }
      tally.add(target, call.call().response().status(),
            reading.paths().patterns().apply(new ObservedPath(target.path())), omissions);
   }

   /**
    * {@code OPTIONS} or {@code HEAD} on a path where {@code GET} matches an
    * operation, or {@code OPTIONS} of a bound flow anywhere.
    */
   private boolean implicit(String method, CallTarget target, CallMatches matches, boolean bound) {
      return IMPLICIT.contains(method)
            && (bound && OPTIONS.equals(method) || operation(new CallTarget(READ, target.path()), matches).isPresent());
   }

   private record CoverageTallies(DocumentedTally documented, UndocumentedTally undocumented) {
   }

   /** Each distinct target matched once against the contract's operations. */
   private record CallMatches(OperationTemplates templates, Map<CallTarget, Optional<OperationMatch>> found) {
      Optional<OperationMatch> of(CallTarget target, PathDecisions decisions) {
         return found.computeIfAbsent(target, key -> templates.match(key, decisions));
      }
   }
}
