package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The OTLP receiver and the traffic of a team space through HTTP (E2.1, E2.2,
 * E2.7; FR-201, FR-202): the reception report, the body attributes a team
 * configured, the team token masked, the isolation of the team spaces, and the
 * refusals of an untrusted input, none of them a 500. The receiver keeps what
 * every test of this application sent: each test reads what its own export
 * changed.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class TrafficReceptionApiIT {
   @Inject
   OtlpReceiver receiver;

   // AC-02 — Spans non HTTP ignorés, AC-03 — Alias d'attribut de corps (FR-202)
   @Test
   void AC02_AC03_theSessionGivesTwelveExchangesThirtyIgnoredSpansAndOneIncompleteThroughTheAlias() {
      JsonPath before = listener();

      assertEquals(200, export(OtlpExports.session()).statusCode());

      JsonPath after = listener();
      assertEquals(List.of(12, 30, 1),
            List.of(after.getInt("exchanges") - before.getInt("exchanges"),
                  after.getInt("ignoredSpans") - before.getInt("ignoredSpans"),
                  after.getInt("incomplete") - before.getInt("incomplete")));
      assertEquals(List.of("http.response.body.content", "response_body"), after.getList("responseBodyAttributes"));
      assertEquals(List.of("http.request.body.content"), after.getList("requestBodyAttributes"));
      assertEquals(7, after.getInt("retentionDays"));
   }

   // E2.7: the token of the team space is shown masked, never whole, with the
   // endpoint a Collector exports to
   @Test
   void theListenerShowsTheTeamTokenMaskedAndTheEndpointOfTheCollector() {
      String listener = given().get("/api/traffic").then().statusCode(200)
            .body("maskedToken", equalTo("fdy_••••••••3f2a"))
            .body("endpoint", equalTo("https://foundry.preprod.local:4318"))
            .body("protocols.find { it.name == 'http-protobuf' }.received", equalTo(true))
            .body("protocols.find { it.name == 'grpc' }.received", equalTo(false)).extract().asString();
      assertTrue(!listener.contains(OtlpExports.PAYMENTS_TOKEN), listener);
   }

   // §11 Isolation: what claims-team exports never reaches payments-team
   @Test
   void anExportWithTheTokenOfAnotherTeamNeverReachesPaymentsTeam() {
      int before = listener().getInt("exchanges");

      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.CLAIMS_TOKEN, OtlpExports.session()).statusCode());

      assertEquals(before, listener().getInt("exchanges"));
   }

   // E2.1: what a standard Collector sends by default, gzip
   @Test
   void aGzipExportIsReceived() {
      int before = listener().getInt("exchanges");

      HttpResponse<String> answer = OtlpExports.post(receiver.port(), "/v1/traces",
            OtlpExports.gzip(OtlpExports.session()), "Content-Type", OtlpExports.PROTOBUF, "Content-Encoding", "gzip",
            "x-foundry-token", OtlpExports.PAYMENTS_TOKEN);

      assertEquals(200, answer.statusCode());
      assertEquals(before + 12, listener().getInt("exchanges"));
   }

   // Error case — an unknown token: 401, nothing kept (E2.7)
   @Test
   void anExportWithoutTokenOrWithAnUnknownOneIsRefused401AndNothingIsKept() {
      int before = listener().getInt("exchanges");

      assertEquals(401, export("fdy_unknown0000000000", OtlpExports.session()).statusCode());
      assertEquals(401,
            OtlpExports.post(receiver.port(), "/v1/traces", OtlpExports.session(), "Content-Type", OtlpExports.PROTOBUF)
                  .statusCode());

      assertEquals(before, listener().getInt("exchanges"));
   }

   // E2.1: Foundry reads OTLP in protobuf, plain or gzip, on POST /v1/traces
   @Test
   void anotherMediaTypeEncodingOrPathIsRefusedWithoutA500() {
      byte[] session = OtlpExports.session();
      int port = receiver.port();

      assertEquals(415, OtlpExports.post(port, "/v1/traces", session, "Content-Type", "application/json",
            "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
      assertEquals(415, OtlpExports.post(port, "/v1/traces", session, "Content-Type", OtlpExports.PROTOBUF,
            "Content-Encoding", "br", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
      assertEquals(404, OtlpExports.post(port, "/v1/metrics", session, "Content-Type", OtlpExports.PROTOBUF,
            "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
   }

   // Untrusted input: a payload that is not an OTLP export, or a gzip that is
   // not one, is refused 400
   @Test
   void aPayloadThatIsNotAnOtlpExportIsRefused400() {
      assertEquals(400, export("not a protobuf export".getBytes(StandardCharsets.UTF_8)).statusCode());
      assertEquals(400,
            OtlpExports.post(receiver.port(), "/v1/traces", OtlpExports.session(), "Content-Type", OtlpExports.PROTOBUF,
                  "Content-Encoding", "gzip", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
   }

   // Untrusted input: over 4 MiB declared, or a valid export whose gzip
   // inflates past 32 times its size (at least 1 MiB, at most 8 MiB), is refused
   // 413 before it is read whole
   @Test
   void anExportTooLargeOrAGzipBombIsRefused413() {
      assertEquals("HTTP/1.1 413 Request Entity Too Large",
            OtlpExports.declaredLengthAnswer(receiver.port(), 5L * 1024 * 1024));

      byte[] bomb = OtlpExports.gzip(OtlpExports
            .export(List.of(new OtlpExports.ServerCall("GET", "/pastry/Baba", 200, "a".repeat(9 * 1024 * 1024))), 0));
      assertTrue(bomb.length < 64 * 1024);
      assertEquals(413, OtlpExports.post(receiver.port(), "/v1/traces", bomb, "Content-Type", OtlpExports.PROTOBUF,
            "Content-Encoding", "gzip", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
   }

   // Untrusted input: the token is checked before a byte of the body is read,
   // and an export must declare its length
   @Test
   void anUnknownTokenIsRefusedBeforeTheBodyAndAnExportWithoutLengthIs411() throws Exception {
      assertEquals("HTTP/1.1 401 Unauthorized",
            OtlpExports.declaredLengthAnswer(receiver.port(), "fdy_unknown0000000000", 1_000_000));

      HttpResponse<String> chunked = java.net.http.HttpClient.newHttpClient().send(
            java.net.http.HttpRequest
                  .newBuilder(java.net.URI.create("http://localhost:" + receiver.port() + "/v1/traces"))
                  .header("Content-Type", OtlpExports.PROTOBUF).header("x-foundry-token", OtlpExports.PAYMENTS_TOKEN)
                  .POST(java.net.http.HttpRequest.BodyPublishers
                        .ofInputStream(() -> new java.io.ByteArrayInputStream(OtlpExports.session())))
                  .build(),
            HttpResponse.BodyHandlers.ofString());
      assertEquals(411, chunked.statusCode());
   }

   // M1, E2.1: exports that stall hold the in-flight budget only until the
   // read timeout (2 s in tests): answered 408, their slots freed; one team
   // space holds at most half the budget, another team's Collector still gets in
   @Test
   void stalledExportsHoldTheBudgetOnlyUntilTheReadTimeoutAndOnlyHalfOfIt() throws Exception {
      List<java.net.Socket> stalled = new java.util.ArrayList<>();
      try {
         for (int index = 0; index < 3; index++) {
            stalled.add(OtlpExports.stall(receiver.port(), OtlpExports.PAYMENTS_TOKEN, 4L * 1024 * 1024));
         }
         awaitExporting(3);

         HttpResponse<String> busy = export(OtlpExports.session());
         assertEquals(429, busy.statusCode());
         assertEquals(java.util.Optional.of("1"), busy.headers().firstValue("Retry-After"));
         assertEquals(200,
               OtlpExports.export(receiver.port(), OtlpExports.CLAIMS_TOKEN, OtlpExports.session()).statusCode());

         for (java.net.Socket socket : stalled) {
            assertEquals("HTTP/1.1 408 Request Timeout", OtlpExports.statusLine(socket));
         }
         awaitExporting(0);
         assertEquals(200, export(OtlpExports.session()).statusCode());
      } finally {
         for (java.net.Socket socket : stalled) {
            socket.close();
         }
      }
   }

   // M2, E2.1: connections that send no request (24 at most in tests, 12 from
   // one address) are closed after the read timeout: they never lock the
   // Collectors out
   @Test
   void idleConnectionsAreClosedAfterTheReadTimeoutAndNeverLockTheCollectorsOut() throws Exception {
      awaitConnections(0);
      List<java.net.Socket> idle = new java.util.ArrayList<>();
      // before the idle timeout (4 s in tests): the read timeout closes them
      long closedBy = System.currentTimeMillis() + 3_500;
      try {
         for (int index = 0; index < 12; index++) {
            idle.add(OtlpExports.idle(receiver.port(), "127.0.0.2"));
         }
         awaitConnections(12);
         try (java.net.Socket beyondItsAddress = OtlpExports.idle(receiver.port(), "127.0.0.2")) {
            assertTrue(OtlpExports.closedWithin(beyondItsAddress, 1_000));
         }
         for (int index = 0; index < 12; index++) {
            idle.add(OtlpExports.idle(receiver.port(), "127.0.0.3"));
         }
         awaitConnections(24);
         try (java.net.Socket beyondAll = OtlpExports.idle(receiver.port(), "127.0.0.4")) {
            assertTrue(OtlpExports.closedWithin(beyondAll, 1_000));
         }

         for (java.net.Socket socket : idle) {
            assertTrue(OtlpExports.closedWithin(socket, (int) Math.max(1, closedBy - System.currentTimeMillis())));
         }
         awaitConnections(0);
         assertEquals(200, export(OtlpExports.session()).statusCode());
      } finally {
         for (java.net.Socket socket : idle) {
            socket.close();
         }
      }
   }

   private void awaitConnections(int expected) throws InterruptedException {
      java.time.Instant deadline = java.time.Instant.now().plusSeconds(5);
      while (receiver.connections() != expected && java.time.Instant.now().isBefore(deadline)) {
         Thread.sleep(50);
      }
      assertEquals(expected, receiver.connections());
   }

   private void awaitExporting(int expected) throws InterruptedException {
      java.time.Instant deadline = java.time.Instant.now().plusSeconds(5);
      while (receiver.exporting() != expected && java.time.Instant.now().isBefore(deadline)) {
         Thread.sleep(50);
      }
      assertEquals(expected, receiver.exporting());
   }

   // E2.3: no API of payments-team without Microcks: the exchanges stay
   // without candidate, and an API without candidate is refused 404
   @Test
   void openingTheCandidatesOfAnApiTrafficDidNotReachIsRefused404() {
      assertEquals(200, export(OtlpExports.session()).statusCode());

      given().contentType("application/json").body("{\"apiName\":\"Unknown API\",\"apiVersion\":\"9.9\"}")
            .post("/api/traffic/candidates").then().statusCode(404)
            .body("message", equalTo("traffic gave no candidate for Unknown API 9.9"));
      given().contentType("application/json").body("{}").post("/api/traffic/candidates").then().statusCode(400);
      given().get("/api/traffic/exchanges").then().statusCode(200).body("path", hasItem("/pastry/Millefeuille"));
   }

   private HttpResponse<String> export(byte[] body) {
      return export(OtlpExports.PAYMENTS_TOKEN, body);
   }

   private HttpResponse<String> export(String token, byte[] body) {
      return OtlpExports.export(receiver.port(), token, body);
   }

   private static JsonPath listener() {
      return given().get("/api/traffic").then().statusCode(200).extract().jsonPath();
   }
}
