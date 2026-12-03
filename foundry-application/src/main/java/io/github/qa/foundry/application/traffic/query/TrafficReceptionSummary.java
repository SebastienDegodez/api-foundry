package io.github.qa.foundry.application.traffic.query;

import java.time.Instant;
import java.util.List;
import java.util.Optional;

/**
 * Read model of the traffic listener of a team space: when it last received an
 * export, the exchanges it keeps, the spans it ignored, the exchanges without
 * response body, its team token masked, the body attributes it reads and its
 * retention in days (E2.2, E2.7, §11 Données); whether its team switched its
 * reception off (E2.5).
 */
public record TrafficReceptionSummary(Optional<Instant> lastReceivedAt, int exchanges, int ignoredSpans,
      long incomplete, Optional<String> maskedToken, List<String> requestBodyAttributes,
      List<String> responseBodyAttributes, long retentionDays, boolean switchedOff) {
   public TrafficReceptionSummary {
      requestBodyAttributes = List.copyOf(requestBodyAttributes);
      responseBodyAttributes = List.copyOf(responseBodyAttributes);
   }
}
