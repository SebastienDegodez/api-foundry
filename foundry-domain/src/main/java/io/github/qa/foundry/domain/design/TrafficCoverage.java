package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * The coverage of one contract by the calls it may take, in both directions
 * (E2.18): the operations it documents that no call matched, the operations a
 * bound flow used that it does not document, and the query parameters its
 * operations do not declare. One pass over the calls, each distinct method and
 * path matched once (E2.3, E2.12); a call whose reading fails is counted and
 * the others go on (§11 Données). An operation no call matched is only listed,
 * never reported (E2.10). Pure and deterministic.
 */
public final class TrafficCoverage {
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
      return new CoverageReport(
            new CoverageFindings(new OperationFindings(documented.unobserved(contract.operationKeys(), omissions),
                  undocumented.operations()), documented.parameters()),
            omissions);
   }

   private void measured(CoverageCall call, CallMatches matches, CoverageTallies tallies, CoverageOmissions omissions) {
      try {
         matches.of(call.call().target(), reading.paths().decisions())
               .flatMap(match -> contract.operation(match.operation()))
               .ifPresentOrElse(operation -> tallies.documented().observe(operation, call.call(), omissions),
                     () -> undocumented(call, tallies.undocumented(), omissions));
      } catch (RuntimeException unreadable) {
         omissions.add(CoverageOmission.UNREAD_CALL, 1);
      }
   }

   private void undocumented(CoverageCall call, UndocumentedTally tally, CoverageOmissions omissions) {
      if (!call.bound()) {
         return;
      }
      CallTarget target = call.call().target();
      tally.add(target.method(), reading.paths().patterns().apply(new ObservedPath(target.path())), omissions);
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
