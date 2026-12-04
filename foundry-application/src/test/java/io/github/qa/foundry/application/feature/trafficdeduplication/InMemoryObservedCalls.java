package io.github.qa.foundry.application.feature.trafficdeduplication;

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
 * In-memory doubles of Traffic observation's gateways the candidates read
 * through {@code ListObservedExchanges}: the exchange log, the team's standard
 * traffic settings and the clock. The OTLP reception that fills the real log is
 * proven by the traffic reception tests.
 */
public final class InMemoryObservedCalls implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   private static final Instant NOW = Instant.parse("2026-12-04T09:30:00Z");
   private static final String JSON = "application/json";

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /**
    * The team space received {@code times} times the call {@code GET /pastry/Chou}
    * answered {@code status}, with these bodies (blank: none), in JSON.
    */
   public void receive(TeamSpaceId teamSpaceId, int times, String request, int status, String requestBody,
         String responseBody) {
      Span span = serverSpan(request, status, requestBody, responseBody);
      List<Span> spans = java.util.stream.IntStream.range(0, times).mapToObj(index -> span).toList();
      append(teamSpaceId, new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
   }

   private static Span serverSpan(String request, int status, String requestBody, String responseBody) {
      int space = request.indexOf(' ');
      Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", request.substring(0, space),
            "url.path", request.substring(space + 1), "http.response.status_code", String.valueOf(status),
            "http.request.header.content-type", JSON, "http.response.header.content-type", JSON));
      if (!requestBody.isBlank()) {
         attributes.put("http.request.body.content", requestBody);
      }
      if (!responseBody.isBlank()) {
         attributes.put("http.response.body.content", responseBody);
      }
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
