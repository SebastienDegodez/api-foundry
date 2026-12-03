package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TraceReader;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.ReceptionSwitch;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * In-memory doubles of the gateways of the OTLP reception: the administrator's
 * tokens, the teams' traffic settings, the exchange log and the clock; the
 * trace reader answers the spans a scenario prepared for a payload, in the
 * encoding it was prepared in, and counts the payloads it read. The OTLP
 * protobuf reader is proven by the foundry-infrastructure tests, the reception
 * on port 4318 and a standard Collector in a container by the foundry-app
 * integration tests.
 */
public final class InMemoryTraffic
      implements
         TrafficTokens,
         TeamTrafficSettings,
         TraceReader,
         ExchangeLog,
         TrafficClock {
   public static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   private final Map<TrafficToken, TeamSpaceId> tokens = new HashMap<>();
   private final Map<TeamSpaceId, TrafficSettings> settings = new HashMap<>();
   private final Map<String, List<Span>> payloads = new HashMap<>();
   private final Map<String, TraceEncoding> encodings = new HashMap<>();
   private final Map<TeamSpaceId, ReceptionSwitch> switches = new HashMap<>();
   private int read;
   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();
   private Instant now = NOW;

   void issue(TrafficToken token, TeamSpaceId teamSpaceId) {
      tokens.put(token, teamSpaceId);
   }

   void configure(TeamSpaceId teamSpaceId, TrafficSettings teamSettings) {
      settings.put(teamSpaceId, teamSettings);
   }

   /** A protobuf payload the trace reader reads as these spans. */
   InputStream payload(List<Span> spans) {
      return payload(TraceEncoding.PROTOBUF, spans);
   }

   /** A payload the trace reader reads as these spans in this encoding only. */
   InputStream payload(TraceEncoding encoding, List<Span> spans) {
      String name = "export-" + payloads.size();
      payloads.put(name, List.copyOf(spans));
      encodings.put(name, encoding);
      return new ByteArrayInputStream(name.getBytes(StandardCharsets.UTF_8));
   }

   void switchOff(TeamSpaceId teamSpaceId) {
      switches.put(teamSpaceId, ReceptionSwitch.OFF);
   }

   /** How many payloads the trace reader read. */
   int read() {
      return read;
   }

   void travelTo(Instant moment) {
      now = moment;
   }

   @Override
   public Optional<TeamSpaceId> teamSpaceOf(TrafficToken token) {
      return Optional.ofNullable(tokens.get(token));
   }

   @Override
   public Optional<TrafficToken> tokenOf(TeamSpaceId teamSpaceId) {
      return tokens.entrySet().stream().filter(issued -> issued.getValue().equals(teamSpaceId)).map(Map.Entry::getKey)
            .findFirst();
   }

   @Override
   public TrafficSettings settingsOf(TeamSpaceId teamSpaceId) {
      return settings.getOrDefault(teamSpaceId, TrafficSettings.standard());
   }

   @Override
   public ReceptionSwitch receptionOf(TeamSpaceId teamSpaceId) {
      return switches.getOrDefault(teamSpaceId, ReceptionSwitch.ON);
   }

   @Override
   public List<Span> spans(TraceEncoding encoding, InputStream payload) {
      read++;
      String name = name(payload);
      return Optional.ofNullable(payloads.get(name)).filter(spans -> encodings.get(name) == encoding)
            .orElseThrow(() -> new TracesNotReadable(new IllegalArgumentException("not a payload of " + encoding)));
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

   private static String name(InputStream payload) {
      try {
         return new String(payload.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   @Override
   public Instant now() {
      return now;
   }
}
