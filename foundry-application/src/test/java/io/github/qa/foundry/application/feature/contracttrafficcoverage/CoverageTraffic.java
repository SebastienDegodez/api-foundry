package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.ReceptionSwitch;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.github.qa.foundry.domain.traffic.Spans;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * In-memory exchange log, traffic settings and clock of the team spaces: an
 * export is kept as the OTLP reception keeps it, at the time it was received,
 * its spans read by the domain into exchanges with their {@code service.name}
 * and query; each team space keeps its traffic 7 days, the standard retention.
 * The OTLP readers are proven by the foundry-infrastructure tests, the
 * reception by the foundry-app integration tests.
 */
final class CoverageTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /** One call a service answered, as its Collector exports it. */
   record Call(String method, String path, Optional<String> query) {
   }

   /** One export of these calls of that service, received that long ago. */
   void export(TeamSpaceId teamSpaceId, String service, List<Call> calls, Duration ago) {
      List<Span> spans = calls.stream().map(call -> span(service, call)).toList();
      append(teamSpaceId, new ReceivedTraffic(NOW.minus(ago), new Spans(spans).receive(BodyAttributes.standard())));
   }

   private static Span span(String service, Call call) {
      Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", call.method(), "url.path",
            call.path(), "http.response.status_code", "200", SpanAttributes.SERVICE, service,
            "http.response.header.content-type", "application/json", "http.response.body.content", "{}"));
      call.query().ifPresent(query -> attributes.put("url.query", query));
      return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
   }

   @Override
   public void append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic) {
      log.computeIfAbsent(teamSpaceId, empty -> new ArrayList<>()).add(traffic);
   }

   @Override
   public TrafficHistory history(TeamSpaceId teamSpaceId) {
      return new TrafficHistory(log.getOrDefault(teamSpaceId, List.of()));
   }

   @Override
   public void forgetBefore(TeamSpaceId teamSpaceId, Instant oldestKept) {
      log.getOrDefault(teamSpaceId, new ArrayList<>()).removeIf(traffic -> traffic.receivedAt().isBefore(oldestKept));
   }

   @Override
   public Set<TeamSpaceId> teamSpaces() {
      return Set.copyOf(log.keySet());
   }

   @Override
   public TrafficSettings settingsOf(TeamSpaceId teamSpaceId) {
      return TrafficSettings.standard();
   }

   @Override
   public ReceptionSwitch receptionOf(TeamSpaceId teamSpaceId) {
      return ReceptionSwitch.ON;
   }

   @Override
   public Instant now() {
      return NOW;
   }
}
