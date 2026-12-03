package io.github.qa.foundry.application.feature.pathpatterns;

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
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * In-memory doubles of Traffic observation's gateways the path patterns read
 * through {@code ListObservedExchanges}: the exchange log, the team's standard
 * traffic settings and the clock. The OTLP reception that fills the real log is
 * proven by the traffic reception tests.
 */
final class InMemoryObservedTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   private static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /**
    * The team space received these calls ({@code GET /orders/C-1042}), each
    * answered 200 with a body.
    */
   void receive(TeamSpaceId teamSpaceId, List<String> calls) {
      List<Span> spans = calls.stream().map(InMemoryObservedTraffic::serverSpan).toList();
      append(teamSpaceId, new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
   }

   private static Span serverSpan(String call) {
      int space = call.indexOf(' ');
      return new Span(SpanKind.SERVER,
            new SpanAttributes(Map.of("http.request.method", call.substring(0, space), "url.path",
                  call.substring(space + 1), "http.response.status_code", "200", "http.response.body.content",
                  "{\"ok\":true}", "http.response.header.content-type", "application/json")));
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
      // nothing expires within a scenario
   }

   @Override
   public Set<TeamSpaceId> teamSpaces() {
      return log.keySet();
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
