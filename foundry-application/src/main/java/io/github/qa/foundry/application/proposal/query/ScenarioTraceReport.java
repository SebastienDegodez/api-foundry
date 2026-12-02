package io.github.qa.foundry.application.proposal.query;

/**
 * Read model of {@link ReportScenarioTraces}: the scenarios traced to an
 * example that would leave, on the scenarios read (E1.3, E5.2).
 */
public record ScenarioTraceReport(int traced, int scenarios) {
}
