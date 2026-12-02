package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.OperationCoverage;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.TechniqueCode;
import java.io.PrintStream;
import java.nio.file.Path;
import java.util.List;

/**
 * Prints what a pipeline run answered, in the person's language: the coverage
 * of each operation and its summary, the verdict of each check with its
 * findings, then what was written, or the failed checks on the error output.
 * Codes, paths and operation keys are printed as they are.
 */
record PipelineReport(Messages messages, PrintStream output, PrintStream errors) {
   private static final String FAILED = "failed";

   void print(PipelineResult result) {
      ContractOverview overview = result.overview();
      output.println(messages.text("report.api", overview.apiName(), overview.apiVersion()));
      OperationCoverageReport coverage = result.coverage();
      coverage.operations().forEach(operation -> output.println(line(operation)));
      output.println(
            messages.text("coverage.summary", coverage.withNominal(), coverage.operationCount(), coverage.withError()));
      output.println(messages.text("checks.heading"));
      result.delivery().verdict().checks().forEach(this::print);
   }

   /** What was written: exit code 0. */
   int written(List<Path> files) {
      files.forEach(file -> output.println(messages.text("report.written", file)));
      return ExitCode.VALID;
   }

   /** The failed checks, named, and nothing written: exit code 2. */
   int failed(DeliveryVerdict verdict) {
      verdict.checks().stream().filter(check -> FAILED.equals(check.outcome())).forEach(this::printFailed);
      errors.println(messages.text("report.nothing-written"));
      return ExitCode.CHECK_FAILED;
   }

   private void printFailed(CheckVerdict check) {
      errors.println(messages.text("report.check-failed", label(check)));
      check.findings().forEach(finding -> errors.println("  " + finding(finding)));
   }

   private String line(OperationCoverage operation) {
      String techniques = operation.techniques().stream().map(TechniqueCode::value)
            .reduce((first, next) -> first + ", " + next).orElseGet(() -> messages.text("coverage.no-technique"));
      return messages.text("coverage.operation", operation.operation().value(), techniques);
   }

   private void print(CheckVerdict check) {
      output.println("  " + messages.text("check.line", label(check), messages.text("outcome." + check.outcome())));
      check.findings().forEach(finding -> output.println("    " + finding(finding)));
   }

   private String label(CheckVerdict check) {
      return messages.text("check." + check.check());
   }

   private String finding(CheckIssue finding) {
      return messages.text("finding." + finding.reason(), finding.path(), finding.detail());
   }
}
