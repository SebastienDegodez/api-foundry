package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.google.protobuf.util.JsonFormat;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.opentelemetry.proto.collector.trace.v1.ExportTraceServiceRequest;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.vertx.core.Vertx;
import io.vertx.core.buffer.Buffer;
import jakarta.inject.Inject;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.time.Duration;
import java.time.Instant;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;

/**
 * The OTLP receiver in its three encodings (E2.1, E2.5; FR-201, FR-205): the
 * same read of Eclair exported by gRPC on its own port, by HTTP/protobuf and by
 * HTTP/JSON gives three identical exchanges; a team space that switched its
 * reception off refuses every encoding with a retry delay past a Collector's
 * retries, and keeps nothing; untrusted gRPC and JSON input is refused without
 * a 500, nor a gRPC {@code INTERNAL} or {@code UNKNOWN}.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class TrafficEncodingsApiIT {
   private static final String PAUSED_TOKEN = "fdy_pau5edpau5edpau5ed";
   private static final String ECLAIR = "/pastry/Eclair-in-three-encodings";
   private static final String JSON = "application/json";

   @Inject
   OtlpReceiver receiver;

   @Inject
   Vertx vertx;

   // AC-01 — Trois encodages, un seul échange (FR-201)
   @Test
   void AC01_theSameReadOfEclairByGrpcHttpProtobufAndHttpJsonGivesThreeIdenticalExchanges() throws Exception {
      byte[] eclair = OtlpExports
            .export(List.of(new ServerCall("GET", ECLAIR, 200, "{\"name\":\"Eclair\",\"price\":3.2}")), 2);

      GrpcExports.Answer grpc = grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(eclair));
      assertEquals(List.of(200, GrpcExports.OK, 5),
            List.of(grpc.httpStatus(), grpc.grpcStatus(), grpc.body().length()));
      assertEquals(200, OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, eclair).statusCode());
      HttpResponse<String> json = OtlpExports.post(receiver.port(), "/v1/traces", json(eclair), "Content-Type", JSON,
            "x-foundry-token", OtlpExports.PAYMENTS_TOKEN);
      assertEquals(List.of(200, "{}", Optional.of(JSON)),
            List.of(json.statusCode(), json.body(), json.headers().firstValue("Content-Type")));
      OtlpExports.kept();

      List<Map<String, Object>> exchanges = given().get("/api/traffic/exchanges").then().statusCode(200).extract()
            .jsonPath().getList("findAll { it.path == '" + ECLAIR + "' }");
      assertEquals(3, exchanges.size(), exchanges.toString());
      assertEquals(1, exchanges.stream().distinct().count(), exchanges.toString());
      assertEquals(List.of("GET", 200, "{\"name\":\"Eclair\",\"price\":3.2}"), List.of(exchanges.get(0).get("method"),
            exchanges.get(0).get("status"), exchanges.get(0).get("responseBody")));
   }

   // E2.1: what a Collector sends by default over gRPC and JSON, gzip
   @Test
   void aGzipExportIsReceivedByGrpcAndByHttpJson() throws Exception {
      int before = listener().getInt("exchanges");

      byte[] session = OtlpExports.session();
      byte[] gzip = OtlpExports.gzip(session);
      assertEquals(GrpcExports.OK,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(true, gzip.length, gzip), "grpc-encoding", "gzip")
                  .grpcStatus());
      assertEquals(200, OtlpExports.post(receiver.port(), "/v1/traces", OtlpExports.gzip(json(session)), "Content-Type",
            JSON, "Content-Encoding", "gzip", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
      OtlpExports.kept();

      assertEquals(before + 24, listener().getInt("exchanges"));
   }

   // AC-03 — Collecte coupée sans effet (FR-205): every encoding refused, with
   // a retry delay past a Collector's 300 s of retries, nothing kept
   @Test
   @TestSecurity(user = "nadia", roles = "paused-team")
   void AC03_aTeamSpaceThatSwitchedItsReceptionOffRefusesEveryEncodingAndKeepsNothing() throws Exception {
      byte[] session = OtlpExports.session();

      GrpcExports.Answer grpc = grpc(PAUSED_TOKEN, GrpcExports.framed(session));
      assertEquals(List.of(200, GrpcExports.UNAVAILABLE), List.of(grpc.httpStatus(), grpc.grpcStatus()));
      byte[] details = grpc.details().orElseThrow();
      assertTrue(new String(details, StandardCharsets.ISO_8859_1).contains("type.googleapis.com/google.rpc.RetryInfo"));
      // RetryInfo { retry_delay: Duration { seconds: 3600 } }
      assertTrue(contains(details, new byte[]{0x0A, 0x03, 0x08, (byte) 0x90, 0x1C}), Arrays.toString(details));

      HttpResponse<String> protobuf = OtlpExports.export(receiver.port(), PAUSED_TOKEN, session);
      HttpResponse<String> json = OtlpExports.post(receiver.port(), "/v1/traces", json(session), "Content-Type", JSON,
            "x-foundry-token", PAUSED_TOKEN);
      for (HttpResponse<String> refused : List.of(protobuf, json)) {
         assertEquals(List.of(503, Optional.of("3600")),
               List.of(refused.statusCode(), refused.headers().firstValue("Retry-After")));
      }

      JsonPath listener = listener();
      assertEquals(List.of(true, false, 0), List.of(listener.getBoolean("switchedOff"),
            listener.getBoolean("receiving"), listener.getInt("exchanges")));
   }

   // Untrusted gRPC input: each refused with its status, never INTERNAL nor
   // UNKNOWN
   @Test
   void untrustedGrpcCallsAreRefusedWithTheirStatus() throws Exception {
      byte[] session = OtlpExports.session();
      byte[] bomb = OtlpExports.gzip(
            OtlpExports.export(List.of(new ServerCall("GET", "/pastry/Baba", 200, "a".repeat(9 * 1024 * 1024))), 0));

      assertEquals(GrpcExports.UNAUTHENTICATED,
            grpc("fdy_unknown0000000000", GrpcExports.framed(session)).grpcStatus());
      assertEquals(GrpcExports.UNAUTHENTICATED, grpc(null, GrpcExports.framed(session)).grpcStatus());
      assertEquals(GrpcExports.INVALID_ARGUMENT, grpc(OtlpExports.PAYMENTS_TOKEN,
            GrpcExports.framed("not a protobuf export".getBytes(StandardCharsets.UTF_8))).grpcStatus());
      assertEquals(GrpcExports.RESOURCE_EXHAUSTED,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(false, 5L * 1024 * 1024, new byte[0])).grpcStatus());
      assertEquals(GrpcExports.RESOURCE_EXHAUSTED,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(true, bomb.length, bomb), "grpc-encoding", "gzip")
                  .grpcStatus());
      assertEquals(GrpcExports.INVALID_ARGUMENT,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(true, bomb.length, bomb)).grpcStatus());
      assertEquals(GrpcExports.UNIMPLEMENTED,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(session), "grpc-encoding", "snappy").grpcStatus());
      assertEquals(GrpcExports.INVALID_ARGUMENT,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(session).appendBuffer(GrpcExports.framed(session)))
                  .grpcStatus());
      assertEquals(GrpcExports.INVALID_ARGUMENT,
            grpc(OtlpExports.PAYMENTS_TOKEN, GrpcExports.framed(false, session.length, Arrays.copyOf(session, 10)))
                  .grpcStatus());
      assertEquals(GrpcExports.INVALID_ARGUMENT,
            grpc(OtlpExports.PAYMENTS_TOKEN, Buffer.buffer(new byte[2])).grpcStatus());
      assertEquals(415,
            OtlpExports.post(receiver.grpcPort(), GrpcExports.EXPORT, GrpcExports.framed(session).getBytes(),
                  "Content-Type", "application/grpc", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
   }

   // Untrusted gRPC input, §11 Innocuité: a client that opens a call, sends part
   // of
   // its message and resets it, then keeps its connection alive with PINGs, still
   // has it closed once
   // the read timeout (2 s in tests) passes without a request, before the idle
   // timeout (4 s) would
   @Test
   void aConnectionWhoseCallWasResetIsClosedAfterTheReadTimeoutDespiteItsPings() throws Exception {
      java.util.concurrent.CompletableFuture<Instant> closed = new java.util.concurrent.CompletableFuture<>();
      io.vertx.core.http.HttpConnection[] opened = new io.vertx.core.http.HttpConnection[1];
      io.vertx.core.http.HttpClient client = vertx
            .httpClientBuilder().with(new io.vertx.core.http.HttpClientOptions()
                  .setProtocolVersion(io.vertx.core.http.HttpVersion.HTTP_2).setHttp2ClearTextUpgrade(false))
            .withConnectHandler(connection -> {
               opened[0] = connection;
               connection.closeHandler(gone -> closed.complete(Instant.now()));
            }).build();
      long pings = -1;
      try {
         io.vertx.core.http.HttpClientRequest call = client
               .request(new io.vertx.core.http.RequestOptions().setMethod(io.vertx.core.http.HttpMethod.POST)
                     .setHost("localhost").setPort(receiver.grpcPort()).setURI(GrpcExports.EXPORT))
               .toCompletionStage().toCompletableFuture().get(10, TimeUnit.SECONDS);
         call.putHeader("content-type", "application/grpc").putHeader("x-foundry-token", OtlpExports.PAYMENTS_TOKEN);
         call.setChunked(true);
         call.write(GrpcExports.framed(false, 1_000, new byte[10])).toCompletionStage().toCompletableFuture().get(10,
               TimeUnit.SECONDS);
         Thread.sleep(200);
         Instant reset = Instant.now();
         call.reset();
         pings = vertx.setPeriodic(300, tick -> opened[0].ping(Buffer.buffer("12345678")));

         Instant gone = closed.get(10, TimeUnit.SECONDS);
         assertTrue(Duration.between(reset, gone).compareTo(Duration.ofMillis(3_500)) < 0,
               "closed " + Duration.between(reset, gone) + " after the reset");
      } finally {
         vertx.cancelTimer(pings);
         client.close();
      }
   }

   // Untrusted JSON input: what is not an OTLP export 400, a gzip bomb 413
   @Test
   void untrustedJsonIsRefusedWithoutA500() {
      byte[] bomb = OtlpExports.gzip(json(
            OtlpExports.export(List.of(new ServerCall("GET", "/pastry/Baba", 200, "a".repeat(9 * 1024 * 1024))), 0)));

      for (String notAnExport : List.of("not json", "[]", "{\"resourceSpans\":{}}", "[".repeat(64) + "]".repeat(64))) {
         assertEquals(400, OtlpExports.post(receiver.port(), "/v1/traces", notAnExport.getBytes(StandardCharsets.UTF_8),
               "Content-Type", JSON, "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode(), notAnExport);
      }
      assertEquals(413, OtlpExports.post(receiver.port(), "/v1/traces", bomb, "Content-Type", JSON, "Content-Encoding",
            "gzip", "x-foundry-token", OtlpExports.PAYMENTS_TOKEN).statusCode());
   }

   private GrpcExports.Answer grpc(String token, Buffer body, String... headers) {
      return GrpcExports.export(vertx, receiver.grpcPort(), token, body, headers);
   }

   /**
    * The export in the JSON encoding of OTLP: lowerCamelCase, kinds as numbers.
    */
   static byte[] json(byte[] protobuf) {
      try {
         return JsonFormat.printer().printingEnumsAsInts().print(ExportTraceServiceRequest.parseFrom(protobuf))
               .getBytes(StandardCharsets.UTF_8);
      } catch (Exception e) {
         throw new IllegalStateException(e);
      }
   }

   static boolean contains(byte[] bytes, byte[] part) {
      for (int start = 0; start + part.length <= bytes.length; start++) {
         if (Arrays.equals(Arrays.copyOfRange(bytes, start, start + part.length), part)) {
            return true;
         }
      }
      return false;
   }

   private static JsonPath listener() {
      return given().get("/api/traffic").then().statusCode(200).extract().jsonPath();
   }
}
