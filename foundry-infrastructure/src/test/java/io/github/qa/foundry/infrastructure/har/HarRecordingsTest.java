package io.github.qa.foundry.infrastructure.har;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.traffic.port.RecordingFieldRepeated;
import io.github.qa.foundry.application.traffic.port.RecordingNotReadable;
import io.github.qa.foundry.application.traffic.port.RecordingTooLarge;
import io.github.qa.foundry.domain.traffic.Exchange;
import io.github.qa.foundry.domain.traffic.HostName;
import io.github.qa.foundry.domain.traffic.RecordedCall;
import io.github.qa.foundry.domain.traffic.Recording;
import io.github.qa.foundry.domain.traffic.ServedHosts;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;
import java.util.Base64;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The HAR reader on the reference {@code pastry-session.har} a browser exported
 * (E2.17) and on untrusted files: what is not a HAR, too many entries, too
 * deep, bodies past their bound or not text.
 */
class HarRecordingsTest {
   private static final int ENTRIES = 2_000;
   private static final int BODY = 256;
   private final HarRecordings reader = new HarRecordings(ENTRIES, BODY);

   @Test
   void theReferenceSessionGives24CallsOf18ToApiPastryAnd6ToItsCdn() throws IOException {
      Recording recording = reader.recording(reference("pastry-session.har"));

      assertEquals(24, recording.calls().size());
      assertEquals(0, recording.ignored().count());
      assertEquals(Map.of(new HostName("api-pastry.preprod.local"), 18L, new HostName("cdn.preprod.local"), 6L),
            recording.calls().stream().collect(
                  java.util.stream.Collectors.groupingBy(RecordedCall::host, java.util.stream.Collectors.counting())));
      Exchange eclair = recording.calls().get(2).exchange();
      assertEquals("GET", eclair.request().line().method().value());
      assertEquals("/pastry/Eclair%20Cafe", eclair.request().line().target().path());
      assertEquals(200, eclair.response().status().value());
      assertEquals(Set.of("accept", "accept-language", "user-agent"),
            eclair.request().message().headers().values().keySet());
      assertEquals("application/json", eclair.response().message().headers().values().get("content-type"));
      assertTrue(eclair.response().message().body().orElseThrow().content().contains("\"Eclair Cafe\""));
      assertFalse(recording.exposedCredentials().any());
   }

   @Test
   void aBase64TextBodyIsDecodedAndABinaryOneLeftOut() throws IOException {
      Recording recording = reader.recording(reference("pastry-session.har"));

      List<RecordedCall> pastries = recording.within(ServedHosts.named(List.of("api-pastry.preprod.local"))).exchanges()
            .stream().map(exchange -> new RecordedCall(new HostName("x"), exchange)).toList();
      assertEquals(18, pastries.size());
      assertTrue(pastries.stream().allMatch(call -> call.exchange().complete()));
      Exchange logo = recording.calls().stream()
            .filter(call -> call.exchange().request().line().target().path().equals("/assets/logo.png")).findFirst()
            .orElseThrow().exchange();
      assertEquals(Optional.empty(), logo.response().message().body());
   }

   @Test
   void theAuthorizationHeadersOfTheSessionWithATokenAreExposed() throws IOException {
      Recording recording = reader.recording(reference("pastry-session-with-token.har"));

      assertEquals(List.of("authorization"), recording.exposedCredentials().headers());
   }

   @Test
   void anEntryThatIsNoHttpCallIsIgnoredAndCounted() {
      Recording recording = reader.recording(har(entry("GET", "http://api.local/a", 0, "", ""),
            entry("GET", "ws://api.local/socket", 101, "", ""), entry("", "http://api.local/b", 200, "", ""),
            entry("GET", "/relative", 200, "", ""), entry("GET", "http://api.local/b?size=S&x=%2F", 200, "", "")));

      assertEquals(4, recording.ignored().count());
      assertEquals(1, recording.calls().size());
      assertEquals(Optional.of("size=S&x=%2F"), recording.calls().get(0).exchange().request().line().target().query());
   }

   @Test
   void aRepeatedHeaderIsJoinedAndABodyPastItsBoundLeftOut() {
      String entry = "{\"request\":{\"method\":\"post\",\"url\":\"https://API.local\",\"headers\":["
            + "{\"name\":\"Accept\",\"value\":\"a\"},{\"name\":\"accept\",\"value\":\"b\"}],"
            + "\"postData\":{\"text\":\"" + "x".repeat(BODY + 1) + "\"}},"
            + "\"response\":{\"status\":201,\"headers\":[],\"content\":{\"text\":\"" + "y".repeat(BODY) + "\"}}}";

      Exchange exchange = reader.recording(har(entry)).calls().get(0).exchange();

      assertEquals("POST", exchange.request().line().method().value());
      assertEquals("/", exchange.request().line().target().path());
      assertEquals("a, b", exchange.request().message().headers().values().get("accept"));
      assertEquals(Optional.empty(), exchange.request().message().body());
      assertEquals(BODY, exchange.response().message().body().orElseThrow().content().length());
   }

   @Test
   void aBase64BodyWhoseDecodedLengthPassesTheBoundIsLeftOutBeforeItIsDecoded() {
      String encoded = Base64.getEncoder().encodeToString("z".repeat(BODY * 6).getBytes(StandardCharsets.UTF_8));
      String within = Base64.getEncoder().encodeToString("é".repeat(BODY / 2).getBytes(StandardCharsets.UTF_8));

      Recording recording = reader.recording(har(base64Entry(encoded), base64Entry(within), base64Entry("@@@")));

      assertEquals(Optional.empty(), recording.calls().get(0).exchange().response().message().body());
      assertEquals("é".repeat(BODY / 2),
            recording.calls().get(1).exchange().response().message().body().orElseThrow().content());
      assertEquals(Optional.empty(), recording.calls().get(2).exchange().response().message().body());
   }

   @Test
   void moreEntriesThanTheBoundAreRefused() {
      HarRecordings small = new HarRecordings(2, BODY);
      String entry = entry("GET", "http://api.local/a", 200, "", "");

      assertEquals(2, small.recording(har(entry, entry)).calls().size());
      RecordingTooLarge refusal = assertThrows(RecordingTooLarge.class,
            () -> small.recording(har(entry, entry, entry)));
      assertEquals(List.of(RecordingTooLarge.Bound.ENTRIES, 2L), List.of(refusal.bound(), refusal.limit()));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "not json", "[]", "{\"log\":{}}", "{\"log\":[]}", "{\"log\":{\"entries\":{}}}",
         "{\"other\":1}", "{\"log\":{\"entries\":[", "{\"log\":{\"entries\":[{\"request\":\"x\"}]}}x"})
   void whatIsNotAHarIsRefused(String file) {
      assertThrows(RecordingNotReadable.class, () -> reader.recording(stream(file)));
   }

   @Test
   void aFileNestedDeeperThanTheBoundIsRefusedWithoutQuotingIt() {
      String deep = "{\"log\":{\"entries\":[" + "[".repeat(40) + "\"secret\"" + "]".repeat(40) + "]}}";

      RecordingNotReadable refusal = assertThrows(RecordingNotReadable.class, () -> reader.recording(stream(deep)));
      assertFalse(refusal.getMessage().contains("secret"));
   }

   @Test
   void otherFieldsAreSkippedAndAnEntryWithoutRequestIsIgnored() {
      String file = "{\"version\":1,\"log\":{\"creator\":{\"name\":\"x\"},\"pages\":[{}],\"entries\":[{}],"
            + "\"comment\":\"c\"},\"after\":[1,2]}";

      Recording recording = reader.recording(stream(file));

      assertEquals(List.of(), recording.calls());
      assertEquals(1, recording.ignored().count());
   }

   @Test
   void anEntryFullOfFieldsNoExchangeNeedsIsWalkedWithoutBeingHeld() {
      String flat = "{\"_x\":[" + String.join(",", java.util.Collections.nCopies(400_000, "{}")) + "],"
            + "\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[],\"extra\":["
            + String.join(",", java.util.Collections.nCopies(100_000, "[1,{\"a\":[]}]")) + "]},"
            + "\"response\":{\"status\":200,\"headers\":{\"not\":\"an array\"},\"content\":{\"text\":{\"nested\":1}}}}";
      Runtime runtime = Runtime.getRuntime();
      System.gc();
      long before = runtime.totalMemory() - runtime.freeMemory();

      Recording recording = reader.recording(har(flat));

      long held = runtime.totalMemory() - runtime.freeMemory() - before;
      assertEquals(1, recording.calls().size());
      assertEquals(Optional.empty(), recording.calls().get(0).exchange().response().message().body());
      assertTrue(held < 64L * 1024 * 1024, "held " + held + " bytes");
   }

   @Test
   void atMost512HeadersOfAMessageAreRead() {
      String headers = String.join(",", java.util.stream.IntStream.range(0, 600)
            .mapToObj(index -> "{\"name\":\"x-h" + index + "\",\"value\":\"v\"}").toList());
      String entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[" + headers
            + "]},\"response\":{\"status\":200,\"headers\":[]}}";

      Recording recording = reader.recording(har(entry));

      assertEquals(HarRecordings.MOST_HEADERS,
            recording.calls().get(0).exchange().request().message().headers().values().size());
   }

   @Test
   void aValueLongerThanAnyBodyRefusesTheFileAsTooLarge() {
      String entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\"},\"response\":{\"status\":200,"
            + "\"content\":{\"text\":\"" + "z".repeat(HarRecordings.MOST_VALUE_CHARACTERS + 1) + "\"}}}";

      RecordingTooLarge refusal = assertThrows(RecordingTooLarge.class, () -> reader.recording(har(entry)));
      assertEquals(RecordingTooLarge.Bound.VALUE_CHARACTERS, refusal.bound());
   }

   @Test
   void manyHeadersArraysInOneRequestAreRefusedBeforeTheirHeadersAreRead() {
      String headers = "\"headers\":["
            + String.join(",",
                  java.util.Collections.nCopies(HarRecordings.MOST_HEADERS, "{\"name\":\"x-h\",\"value\":\"v\"}"))
            + "]";
      String entry = "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\","
            + String.join(",", java.util.Collections.nCopies(200, headers)) + "},\"response\":{\"status\":200}}";

      RecordingFieldRepeated refusal = assertThrows(RecordingFieldRepeated.class, () -> reader.recording(har(entry)));
      assertEquals("request.headers", refusal.field());
      assertFalse(refusal.getMessage().contains("x-h"), refusal::getMessage);
   }

   @ParameterizedTest
   @ValueSource(strings = {"{\"log\":{\"entries\":[]},\"log\":{\"entries\":[]}}",
         "{\"log\":{\"entries\":[],\"entries\":[]}}", "{\"log\":{\"entries\":[{\"request\":{},\"request\":{}}]}}",
         "{\"log\":{\"entries\":[{\"response\":{\"status\":200,\"status\":404}}]}}",
         "{\"log\":{\"entries\":[{\"response\":{\"content\":{},\"content\":{}}}]}}",
         "{\"log\":{\"entries\":[{\"response\":{\"content\":{\"text\":\"a\",\"text\":\"b\"}}}]}}",
         "{\"log\":{\"entries\":[{\"request\":{\"headers\":[{\"name\":\"a\",\"name\":\"b\"}]}}]}}"})
   void aFieldTheReaderReadsNamedTwiceInOneObjectIsRefused(String file) {
      assertThrows(RecordingFieldRepeated.class, () -> reader.recording(stream(file)));
   }

   @Test
   void unknownFieldsNamedTwiceAreSkippedAsAnyOther() {
      Recording recording = reader.recording(stream("{\"log\":{\"x\":1,\"x\":2,\"entries\":[{\"_t\":1,\"_t\":2,"
            + "\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\"},\"response\":{\"status\":200}}]}}"));

      assertEquals(1, recording.calls().size());
   }

   @Test
   void oneHeaderRepeatedUpToTheBoundIsJoinedOnceAndTheHeadersOfAMessageAreBounded() {
      String value = "v".repeat(1024);
      String repeated = String.join(",", java.util.Collections.nCopies(HarRecordings.MOST_HEADERS,
            "{\"name\":\"x-h\",\"value\":\"" + value + "\"}"));
      Recording recording = reader.recording(har("{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\","
            + "\"headers\":[" + repeated + "]},\"response\":{\"status\":200}}"));
      assertEquals(HarRecordings.MOST_HEADERS * (value.length() + 2) - 2,
            recording.calls().get(0).exchange().request().message().headers().values().get("x-h").length());

      String large = "w".repeat(HarRecordings.MOST_VALUE_CHARACTERS / 2);
      String twoLarge = "{\"name\":\"x-a\",\"value\":\"" + large + "\"},{\"name\":\"x-b\",\"value\":\"" + large + "\"}";
      RecordingTooLarge refusal = assertThrows(RecordingTooLarge.class,
            () -> reader.recording(har("{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\","
                  + "\"headers\":[" + twoLarge + "]},\"response\":{\"status\":200}}")));
      assertEquals(RecordingTooLarge.Bound.VALUE_CHARACTERS, refusal.bound());
   }

   @Test
   void aScalarWhereAnObjectIsExpectedGivesNoCall() {
      Recording recording = reader.recording(har("1", "{\"request\":3,\"response\":[1]}",
            "{\"request\":{\"method\":{\"a\":1},\"url\":\"http://api.local/a\",\"headers\":3,"
                  + "\"postData\":2},\"response\":{\"status\":\"200\",\"content\":3}}"));

      assertEquals(3, recording.ignored().count());
   }

   private static String entry(String method, String url, int status, String requestBody, String responseBody) {
      return "{\"request\":{\"method\":\"" + method + "\",\"url\":\"" + url + "\",\"headers\":[{\"name\":"
            + "\":authority\",\"value\":\"api.local\"}],\"postData\":{\"text\":\"" + requestBody + "\"}},"
            + "\"response\":{\"status\":" + status + ",\"headers\":[],\"content\":{\"text\":\"" + responseBody
            + "\"}}}";
   }

   private static String base64Entry(String encoded) {
      return "{\"request\":{\"method\":\"GET\",\"url\":\"http://api.local/a\",\"headers\":[]},"
            + "\"response\":{\"status\":200,\"headers\":[],\"content\":{\"encoding\":\"base64\",\"text\":\"" + encoded
            + "\"}}}";
   }

   private static InputStream har(String... entries) {
      return stream("{\"log\":{\"entries\":[" + String.join(",", entries) + "]}}");
   }

   private static InputStream stream(String text) {
      return new ByteArrayInputStream(text.getBytes(StandardCharsets.UTF_8));
   }

   private static InputStream reference(String file) throws IOException {
      return HarRecordingsTest.class.getResource("/reference/pastry-session-har/" + file).openStream();
   }

}
