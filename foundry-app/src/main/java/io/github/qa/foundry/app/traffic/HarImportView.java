package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.command.HarImportReport;

/**
 * The report of one HAR import, as zone 3 of the Sources screen shows it
 * (E2.17): the exchanges added, the entries ignored, the exchanges without
 * their response body.
 */
public record HarImportView(int exchanges, int ignored, long incomplete) {
   static HarImportView of(HarImportReport report) {
      return new HarImportView(report.exchanges(), report.ignored(), report.incomplete());
   }
}
