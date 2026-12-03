package io.github.qa.foundry.domain.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.time.Instant;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * What makes a span an exchange, how its attributes are read (E2.2, E2.7), the
 * retention (§11 Données) and the team token (E2.7): technical cases the
 * acceptance criteria do not decide one by one, swept here.
 */
class SpansTest {
   private static final Map<String, String> READ = Map.of("http.request.method", "GET", "url.path",
         "/pastry/Millefeuille", "http.response.status_code", "200");

   @ParameterizedTest(name = "{0}")
   @ValueSource(strings = {"UNSPECIFIED", "INTERNAL", "CLIENT", "PRODUCER", "CONSUMER"})
   void onlyAServerSpanBecomesAnExchange(SpanKind kind) {
      assertEquals(Optional.empty(), new Span(kind, new SpanAttributes(READ)).exchange(BodyAttributes.standard()));
   }

   @ParameterizedTest(name = "without {0}")
   @ValueSource(strings = {"http.request.method", "url.path", "http.response.status_code"})
   void aServerSpanWithoutMethodPathOrStatusIsIgnored(String missing) {
      Map<String, String> attributes = new HashMap<>(READ);
      attributes.remove(missing);

      Reception reception = new Spans(List.of(new Span(SpanKind.SERVER, new SpanAttributes(attributes))))
            .receive(BodyAttributes.standard());

      assertEquals(List.of(0, 1), List.of(reception.exchanges().count(), reception.ignored().count()));
   }

   @ParameterizedTest(name = "status {0} kept: {1}")
   @CsvSource({"200, true", "100, true", "599, true", "099, false", "600, false", "20, false", "OK, false",
         "' ', false"})
   void theStatusIsAThreeDigitCode(String status, boolean kept) {
      Map<String, String> attributes = new HashMap<>(READ);
      attributes.put("http.response.status_code", status);

      assertEquals(kept,
            new Span(SpanKind.SERVER, new SpanAttributes(attributes)).exchange(BodyAttributes.standard()).isPresent());
   }

   @Test
   void headerNamesAreLowerCasedTheFirstInNameOrderKept() {
      Map<String, String> attributes = new HashMap<>(READ);
      attributes.putAll(Map.of("http.request.header.Accept", "text/plain", "http.request.header.accept",
            "application/json", "http.request.header.X-Request-Id", "42"));

      Exchange exchange = new Span(SpanKind.SERVER, new SpanAttributes(attributes)).exchange(BodyAttributes.standard())
            .orElseThrow();

      assertEquals(Map.of("accept", "text/plain", "x-request-id", "42"),
            exchange.request().message().headers().values());
   }

   @Test
   void theExchangeKeepsQueryHeadersAndTheFirstBodyAttributeThatCarriesOne() {
      Map<String, String> attributes = new HashMap<>(READ);
      attributes.putAll(Map.of("url.query", "size=S", "http.request.header.accept", "application/json",
            "http.response.header.content-type", "application/json", "http.request.body.content", " ", "request_body",
            "{\"size\":\"S\"}", "response_body", "{\"alias\":true}", "http.response.body.content",
            "{\"standard\":true}", "db.system.name", "postgresql"));

      Exchange exchange = new Span(SpanKind.SERVER, new SpanAttributes(attributes))
            .exchange(BodyAttributes.withAliases(List.of(" request_body ", ""), List.of("response_body")))
            .orElseThrow();

      assertEquals(
            new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Millefeuille", Optional.of("size=S"))),
            exchange.request().line());
      assertEquals(Map.of("accept", "application/json"), exchange.request().message().headers().values());
      assertEquals(Optional.of(new MessageBody("{\"size\":\"S\"}")), exchange.request().message().body());
      assertEquals(Map.of("content-type", "application/json"), exchange.response().message().headers().values());
      assertEquals(Optional.of(new MessageBody("{\"standard\":true}")), exchange.response().message().body());
      assertEquals(new StatusCode(200), exchange.response().status());
      assertEquals(List.of("http.request.body.content", "request_body"), BodyAttributes
            .withAliases(List.of(" request_body ", "", "http.request.body.content"), List.of()).request().names());
   }

   @Test
   void theReportCountsExchangesIgnoredSpansAndIncompleteExchanges() {
      Span complete = new Span(SpanKind.SERVER, new SpanAttributes(with(READ, "http.response.body.content", "{}")));
      Span incomplete = new Span(SpanKind.SERVER, new SpanAttributes(READ));
      Span query = new Span(SpanKind.CLIENT, new SpanAttributes(Map.of("db.system.name", "postgresql")));

      Reception reception = new Spans(List.of(complete, incomplete, query, query)).receive(BodyAttributes.standard());

      assertEquals(List.of(2, 2, 1L), List.of(reception.exchanges().count(), reception.ignored().count(),
            reception.exchanges().incompleteCount()));
   }

   @Test
   void theHistoryKeepsWhatItsRetentionKeepsAndCountsIt() {
      Instant now = Instant.parse("2026-12-03T14:02:00Z");
      RetentionPeriod week = RetentionPeriod.defaultPeriod();
      Reception one = new Spans(List.of(new Span(SpanKind.SERVER, new SpanAttributes(READ)),
            new Span(SpanKind.CLIENT, new SpanAttributes(Map.of())))).receive(BodyAttributes.standard());
      TrafficHistory history = new TrafficHistory(
            List.of(new ReceivedTraffic(week.oldestKept(now).minusSeconds(1), one),
                  new ReceivedTraffic(week.oldestKept(now), one), new ReceivedTraffic(now, one)));

      TrafficHistory kept = history.keptSince(week.oldestKept(now));

      assertEquals(List.of(2, 2, 2L),
            List.of(kept.exchanges().count(), kept.ignoredCount(), kept.exchanges().incompleteCount()));
      assertEquals(Optional.of(now), kept.lastReceivedAt());
      assertEquals(Optional.empty(), TrafficHistory.empty().lastReceivedAt());
      assertEquals(7, week.days());
   }

   @ParameterizedTest(name = "{0} days")
   @ValueSource(longs = {0, -1})
   void aRetentionIsAtLeastOneDay(long days) {
      assertThrows(RetentionPeriodInvalid.class, () -> RetentionPeriod.ofDays(days));
      assertEquals(1, RetentionPeriod.ofDays(1).days());
   }

   @Test
   void aTokenIsShownMaskedOnly() {
      TrafficToken token = new TrafficToken("fdy_5b0e9c71d4a2e83f2a");

      assertEquals("fdy_••••••••3f2a", token.masked());
      assertEquals("fdy_••••••••3f2a", token.toString());
      assertEquals("••••••••3f2a", new TrafficToken("5b0e9c71d4a2e83f2a").masked());
      assertEquals("••••••••cret", new TrafficToken("almost_the_whole_secret").masked());
   }

   @ParameterizedTest(name = "«{0}»")
   @ValueSource(strings = {"fdy_5b0e9c71d4a", "fdy_5b0e9c71 d4a2e83f2a", "fdy_5b0e9c71\td4a2e83f2a"})
   void aTokenHoldsAtLeastSixteenCharactersAndNoSpace(String value) {
      assertThrows(TrafficTokenInvalid.class, () -> new TrafficToken(value));
      assertEquals(16, new TrafficToken("fdy_5b0e9c71d4a2").value().length());
   }

   @Test
   void aMissingTokenIsInvalid() {
      assertThrows(TrafficTokenInvalid.class, () -> new TrafficToken(null));
   }

   @Test
   void attributeNamesHeadersAndSpanAttributesAreEqualByValue() {
      AttributeNames names = new AttributeNames(List.of("http.response.body.content", "response_body"));
      Headers headers = new Headers(new java.util.TreeMap<>(Map.of("accept", "application/json")));
      SpanAttributes attributes = new SpanAttributes(Map.of("url.path", "/pastry/Baba"));

      assertEquals(List.of(true, true, true),
            List.of(names.equals(new AttributeNames(List.of("http.response.body.content", "response_body"))),
                  headers.equals(new Headers(new java.util.TreeMap<>(Map.of("accept", "application/json")))),
                  attributes.equals(new SpanAttributes(Map.of("url.path", "/pastry/Baba")))));
      assertEquals(List.of(false, false, false),
            List.of(names.equals(new AttributeNames(List.of("response_body"))),
                  headers.equals(new Headers(new java.util.TreeMap<>(Map.of("accept", "text/plain")))),
                  attributes.equals(new SpanAttributes(Map.of("url.path", "/pastry/Eclair")))));
      assertEquals(List.of(false, false, false),
            List.of(names.equals(names.names()), headers.equals(headers.values()), attributes.equals("/pastry/Baba")));
      assertEquals(
            List.of(names.names().hashCode(), headers.values().hashCode(),
                  Map.of("url.path", "/pastry/Baba").hashCode()),
            List.of(names.hashCode(), headers.hashCode(), attributes.hashCode()));
   }

   private static Map<String, String> with(Map<String, String> attributes, String name, String value) {
      Map<String, String> copy = new HashMap<>(attributes);
      copy.put(name, value);
      return copy;
   }
}
