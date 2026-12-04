package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.application.design.api.TransitionCoverage;
import io.github.qa.foundry.application.proposal.query.OperationCoverage;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.ScenarioTraceReport;
import io.github.qa.foundry.application.proposal.query.TechniqueCode;
import java.util.List;

/**
 * The coverage of a proposal as JSON (E5.2): the operations of its contract,
 * how many have a nominal and an error example, how many each technique covers,
 * in the order of the Overview (PRD §19, zone 7), each operation with its
 * technique codes and whether an error example covers it, and the Gherkin
 * scenarios traced on those read, and the transitions of the source contract's
 * lifecycles covered on those possible (E3.5).
 */
public record CoverageView(int operationCount, int withNominal, int withError, List<TechniqueView> techniques,
      List<OperationView> operations, ScenariosView scenarios, TransitionCoverage transitions) {
   /** The techniques of the Overview, in its order. */
   private static final List<String> TECHNIQUES = List.of("equivalence-partitions", "boundary-values", "nominal",
         "declared-error", "constraint-negative");

   /** A technique and the operations it covers. */
   public record TechniqueView(String technique, int covered) {
   }

   /**
    * An operation, its technique codes and whether an error example covers it; the
    * page flags it « no error case » otherwise.
    */
   public record OperationView(String operation, List<String> techniques, boolean errorCase) {
   }

   /** The scenarios traced to an example that would leave, on those read. */
   public record ScenariosView(int traced, int total) {
   }

   static CoverageView of(OperationCoverageReport report, ScenarioTraceReport scenarios,
         TransitionCoverage transitions) {
      return new CoverageView(report.operationCount(), report.withNominal(), report.withError(),
            TECHNIQUES.stream().map(code -> new TechniqueView(code, report.coveredBy(new TechniqueCode(code))))
                  .toList(),
            report.operations().stream().map(CoverageView::operation).toList(),
            new ScenariosView(scenarios.traced(), scenarios.scenarios()), transitions);
   }

   private static OperationView operation(OperationCoverage coverage) {
      return new OperationView(coverage.operation().value(),
            coverage.techniques().stream().map(TechniqueCode::value).toList(), coverage.hasError());
   }
}
