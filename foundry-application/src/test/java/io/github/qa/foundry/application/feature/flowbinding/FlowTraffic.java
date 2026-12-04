package io.github.qa.foundry.application.feature.flowbinding;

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
 * into exchanges, each with the {@code service.name} the OTLP reader gives
 * every span of its resource and the span's {@code server.address}. The OTLP
 * readers are proven by the foundry-infrastructure tests, the reception by the
 * foundry-app integration tests.
 */
final class FlowTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();

   /** One export of these reads of a path by that service, on that host. */
   void export(TeamSpaceId teamSpaceId, int reads, String path, String service, Optional<String> host) {
      List<Span> spans = new ArrayList<>();
      for (int read = 0; read < reads; read++) {
         Map<String, String> attributes = new HashMap<>(
               Map.of("http.request.method", "GET", "url.path", path, "http.response.status_code", "200",
                     SpanAttributes.SERVICE, service, "http.response.header.content-type", "application/json"));
         host.ifPresent(name -> attributes.put("server.address", name));
         spans.add(new Span(SpanKind.SERVER, new SpanAttributes(attributes)));
      }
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
