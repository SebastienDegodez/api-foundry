package io.github.qa.foundry.application.feature.scenarioworkflows;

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
import java.util.stream.IntStream;

/**
 * In-memory exchange log, traffic settings and clock of the payments team (the
 * exchange log is an internal gateway, in-memory by policy): an export is kept
 * as the OTLP reception keeps it, its spans read by the domain into exchanges
 * with their response headers and bodies. The OTLP readers are proven by the
 * foundry-infrastructure tests, the reception by the foundry-app integration
 * tests.
 */
public final class PaymentsTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   private static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");
   private static final String JSON = "application/json";

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /**
    * That many calls of {@code METHOD /path} answered {@code 201} with this
    * {@code Location} header and this JSON body, as one export of the team.
    */
   void creations(TeamSpaceId teamSpaceId, String operation, int count, String location, String body) {
      answered(teamSpaceId, operation, 201, count, Map.of("http.response.header.location", location), body);
   }

   /**
    * That many calls of {@code METHOD /path} answered with this status, these
    * response headers and this JSON body, as one export of the team.
    */
   void answered(TeamSpaceId teamSpaceId, String operation, int status, int count, Map<String, String> headers,
         String body) {
      String[] call = operation.split(" ", 2);
      List<Span> spans = IntStream.range(0, count).mapToObj(index -> {
         Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", call[0], "url.path", call[1],
               "http.response.status_code", String.valueOf(status), SpanAttributes.SERVICE, "order-api",
               "http.response.header.content-type", JSON, "http.response.body.content", body));
         attributes.putAll(headers);
         return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
      }).toList();
      append(teamSpaceId, new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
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
