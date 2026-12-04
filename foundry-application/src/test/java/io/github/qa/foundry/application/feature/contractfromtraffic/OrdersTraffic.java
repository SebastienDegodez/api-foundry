package io.github.qa.foundry.application.feature.contractfromtraffic;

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
import java.util.Optional;
import java.util.Set;

/**
 * In-memory exchange log, traffic settings and clock of the team spaces: an
 * export is kept as the OTLP reception keeps it, its spans read by the domain
 * into exchanges with their {@code service.name}, request and response bodies
 * and query. The OTLP readers are proven by the foundry-infrastructure tests,
 * the reception by the foundry-app integration tests.
 */
final class OrdersTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   private static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");
   private static final String JSON = "application/json";

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /** One call a service answered, as its Collector exports it. */
   record Call(String method, String path, Optional<String> query, Optional<String> requestBody, int status,
         Optional<String> responseBody) {
      static Call post(String path, String requestBody, String responseBody) {
         return new Call("POST", path, Optional.empty(), Optional.of(requestBody), 201, Optional.of(responseBody));
      }

      static Call get(String path, String responseBody) {
         return new Call("GET", path, Optional.empty(), Optional.empty(), 200, Optional.of(responseBody));
      }

      Call withQuery(String text) {
         return new Call(method, path, Optional.of(text), requestBody, status, responseBody);
      }
   }

   /** One export of these calls of that service. */
   void export(TeamSpaceId teamSpaceId, String service, List<Call> calls) {
      List<Span> spans = calls.stream().map(call -> span(service, call)).toList();
      append(teamSpaceId, new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
   }

   private static Span span(String service, Call call) {
      Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", call.method(), "url.path",
            call.path(), "http.response.status_code", String.valueOf(call.status()), SpanAttributes.SERVICE, service,
            "http.response.header.content-type", JSON));
      call.query().ifPresent(query -> attributes.put("url.query", query));
      call.requestBody().ifPresent(body -> {
         attributes.put("http.request.body.content", body);
         attributes.put("http.request.header.content-type", JSON);
      });
      call.responseBody().ifPresent(body -> attributes.put("http.response.body.content", body));
      return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
   }

   /**
    * Forgets the oldest receptions of the team space, as the bounded log does once
    * it is full.
    */
   void forgetOldest(TeamSpaceId teamSpaceId, int receptions) {
      List<ReceivedTraffic> kept = log.getOrDefault(teamSpaceId, new ArrayList<>());
      kept.subList(0, Math.min(receptions, kept.size())).clear();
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
