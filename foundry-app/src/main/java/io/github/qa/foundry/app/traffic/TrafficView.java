package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.traffic.query.TrafficReceptionSummary;
import java.util.List;

/**
 * The traffic listener of the caller's team space, as zones 3 and 4 of the
 * Sources screen show it (PRD §19): whether its team switched it off (E2.5),
 * whether it received traffic and when, its reception report, the protocols it
 * receives, its team token masked, the body attributes it reads, its retention,
 * and the endpoint a Collector exports to.
 */
public record TrafficView(boolean receiving, boolean switchedOff, String lastReceivedAt, int exchanges,
      int ignoredSpans, long incomplete, String maskedToken, List<String> requestBodyAttributes,
      List<String> responseBodyAttributes, long retentionDays, String endpoint, List<Protocol> protocols) {
   /** A protocol of OTLP, its port and path, and whether Foundry receives it. */
   public record Protocol(String name, String address, boolean received) {
   }

   static TrafficView of(TrafficReceptionSummary summary, String endpoint) {
      return new TrafficView(summary.lastReceivedAt().isPresent() && !summary.switchedOff(), summary.switchedOff(),
            summary.lastReceivedAt().map(Object::toString).orElse(null), summary.exchanges(), summary.ignoredSpans(),
            summary.incomplete(), summary.maskedToken().orElse(null), summary.requestBodyAttributes(),
            summary.responseBodyAttributes(), summary.retentionDays(), endpoint,
            List.of(new Protocol("grpc", ":4317", true), new Protocol("http-protobuf", ":4318 /v1/traces", true),
                  new Protocol("http-json", ":4318 /v1/traces", true)));
   }
}
