package io.github.qa.foundry.application.feature.fielddivergences;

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
 * In-memory exchange log, traffic settings and clock of the team spaces: an
 * export is kept as the OTLP reception keeps it, its spans read by the domain
 * into exchanges, each with the {@code service.name} and the trace id the OTLP
 * reader gives every span. The OTLP readers are proven by the
 * foundry-infrastructure tests, the reception by the foundry-app integration
 * tests.
 */
public final class DivergenceTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   static final Instant NOW = Instant.parse("2026-12-04T09:30:00Z");

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();
   private int traces;

   /** One HTTP server call of a service, as its Collector records it. */
   public record ServerCall(String method, String path, String query, int status, String requestBody,
         String responseBody, Map<String, String> responseHeaders) {
   }

   /**
    * One export of these calls by that service, each in a trace of its own,
    * numbered in the order exported: the n-th call of the scenario has the trace
    * id {@code n} written on 32 hexadecimal characters.
    */
   public void export(TeamSpaceId teamSpaceId, String service, List<ServerCall> calls) {
      List<Span> spans = new ArrayList<>();
      for (ServerCall call : calls) {
         traces++;
         Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", call.method(), "url.path",
               call.path(), "http.response.status_code", String.valueOf(call.status()), SpanAttributes.SERVICE, service,
               "http.response.header.content-type", "application/json", SpanAttributes.TRACE, trace(traces),
               "http.request.header.authorization", "Bearer secret-of-ines"));
         if (!call.query().isEmpty()) {
            attributes.put("url.query", call.query());
         }
         if (!call.requestBody().isEmpty()) {
            attributes.put("http.request.body.content", call.requestBody());
         }
         if (!call.responseBody().isEmpty()) {
            attributes.put("http.response.body.content", call.responseBody());
         }
         call.responseHeaders().forEach((name, value) -> attributes.put("http.response.header." + name, value));
         spans.add(new Span(SpanKind.SERVER, new SpanAttributes(attributes)));
      }
      append(teamSpaceId, new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
   }

   /** The trace id of the n-th call exported. */
   static String trace(int number) {
      return String.format("%032x", number);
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
