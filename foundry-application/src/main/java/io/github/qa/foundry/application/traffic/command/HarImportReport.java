package io.github.qa.foundry.application.traffic.command;

/**
 * The report of one HAR import: the exchanges it added, the entries it ignored
 * (another host, or no HTTP call) and the exchanges without their response body
 * (E2.17).
 */
public record HarImportReport(int exchanges, int ignored, long incomplete) {
}
