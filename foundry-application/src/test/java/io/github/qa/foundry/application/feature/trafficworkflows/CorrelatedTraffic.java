package io.github.qa.foundry.application.feature.trafficworkflows;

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
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.IntStream;

/**
 * In-memory exchange log, traffic settings and clock of the payments team (the
 * exchange log is an internal gateway, in-memory by policy): sessions of calls
 * kept as the OTLP reception keeps them, one export per group of sessions,
 * their calls interleaved as concurrent users make them. Each session has its
 * own order and payment ids, its own correlation id or trace id: every value
 * the traffic carries is remembered, so that a scenario can check that none
 * reaches a proposed file. The OTLP readers are proven by the
 * foundry-infrastructure tests, the reception by the foundry-app integration
 * tests.
 */
final class CorrelatedTraffic implements ExchangeLog, TeamTrafficSettings, TrafficClock {
   private static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");

   private final Map<TeamSpaceId, List<ReceivedTraffic>> log = new HashMap<>();
   private final Set<String> values = new LinkedHashSet<>();
   private int sessions;
   private int calls;

   /**
    * That many sessions, each calling these operations in order, each correlated
    * by its own value of that request header, or, without header, by its own trace
    * id only.
    */
   void sessions(TeamSpaceId teamSpaceId, int count, String header, List<String> operations) {
      List<Integer> numbers = IntStream.range(0, count).map(index -> ++sessions).boxed().toList();
      List<Span> spans = new ArrayList<>();
      for (String operation : operations) {
         numbers.forEach(number -> spans.add(call(number, header, operation)));
      }
      log.computeIfAbsent(teamSpaceId, empty -> new ArrayList<>())
            .add(new ReceivedTraffic(NOW, new Spans(spans).receive(BodyAttributes.standard())));
   }

   /** Every value the kept calls carry: ids, correlation ids, trace ids. */
   Set<String> values() {
      return Set.copyOf(values);
   }

   private Span call(int session, String header, String operation) {
      String order = remembered("ORD-%05d".formatted(7000 + session));
      String payment = remembered("PAY-%05d".formatted(9000 + session));
      String[] line = operation.split(" ", 2);
      String path = line[1].replace("{orderId}", order).replace("{paymentId}", payment);
      boolean creation = line[0].equals("POST");
      String body = path.endsWith("/payments") || path.startsWith("/payments")
            ? "{\"id\":\"" + payment + "\",\"status\":\"ACCEPTED\"}"
            : "{\"id\":\"" + order + "\",\"status\":\"CREATED\"}";
      Map<String, String> attributes = new HashMap<>(Map.of("http.request.method", line[0], "url.path", path,
            "http.response.status_code", creation ? "201" : "200", SpanAttributes.SERVICE, "order-api",
            "http.response.header.content-type", "application/json", "http.response.body.content", body));
      if (header.isEmpty()) {
         attributes.put(SpanAttributes.TRACE, remembered("%032x".formatted(0xabc000L + session)));
      } else {
         attributes.put("http.request.header." + header, remembered("journey-%04d-c0ffee".formatted(session)));
         attributes.put(SpanAttributes.TRACE, remembered("%032x".formatted(0xdef000000L + ++calls)));
      }
      return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
   }

   private String remembered(String value) {
      values.add(value);
      return value;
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
