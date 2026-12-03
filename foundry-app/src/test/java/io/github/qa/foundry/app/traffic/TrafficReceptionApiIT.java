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

   // Untrusted input: over 4 MiB declared, or a gzip that inflates over 16 MiB,
   // is refused 413 before it is read whole
   @Test
   void anExportTooLargeOrAGzipBombIsRefused413() {
      assertEquals("HTTP/1.1 413 Request Entity Too Large",
            OtlpExports.declaredLengthAnswer(receiver.port(), 5L * 1024 * 1024));

      byte[] bomb = OtlpExports.gzip(new byte[17 * 1024 * 1024]);
      assertTrue(bomb.length < 4 * 1024 * 1024);
      assertEquals(413, OtlpExports.post(receiver.port(), "/v1/traces", bomb, "Content-Type", OtlpExports.PROTOBUF,
            "Content-Encoding", "gzip", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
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
