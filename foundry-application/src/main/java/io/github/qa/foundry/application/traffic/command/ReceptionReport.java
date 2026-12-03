package io.github.qa.foundry.application.traffic.command;

/**
 * The report of one export: the exchanges it gave, the spans it ignored and the
 * exchanges without their response body (E2.3, E2.7).
 */
public record ReceptionReport(int exchanges, int ignoredSpans, long incomplete) {
}
