package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.sun.net.httpserver.HttpServer;
import io.opentelemetry.api.OpenTelemetry;
import io.opentelemetry.api.trace.Span;
import io.opentelemetry.api.trace.SpanKind;
import io.opentelemetry.api.trace.Tracer;
import io.opentelemetry.exporter.otlp.trace.OtlpGrpcSpanExporter;
import io.opentelemetry.sdk.common.CompletableResultCode;
import io.opentelemetry.sdk.trace.SdkTracerProvider;
import io.opentelemetry.sdk.trace.data.SpanData;
import io.opentelemetry.sdk.trace.export.BatchSpanProcessor;
import io.opentelemetry.sdk.trace.export.SpanExporter;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.io.IOException;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.util.ArrayList;
import java.util.Collection;
import java.util.List;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;

/**
 * Collection off the request's path, switched off without effect (E2.5,
 * NFR-003; FR-205, AC-03): an application instrumented with the OpenTelemetry
 * SDK, as a team's service is, answers its requests while it exports its server
 * spans in gRPC to Foundry. A short load measures its response times without
 * Foundry, exporting to a team space that receives, and exporting to one that
 * switched its reception off: they stay the same, the export of the
 * switched-off team space is refused, and nothing of it is kept.
 */
@QuarkusTest
@TestSecurity(user = "nadia", roles = "paused-team")
class ReceptionInnocuityIT {
   private static final String PAUSED_TOKEN = "fdy_pau5edpau5edpau5ed";
   private static final int REQUESTS = 300;
   /** What a shared CI runner may add to the 95th percentile, export or not. */
   private static final Duration TOLERANCE = Duration.ofMillis(50);

   @Inject
   OtlpReceiver receiver;

   @Inject
   io.vertx.core.Vertx vertx;

   // AC-03 — Collecte coupée sans effet (FR-205, NFR-003)
   @Test
   void AC03_theResponseTimesOfTheObservedApplicationStayTheSameWithFoundryReceivingOrSwitchedOff() throws Exception {
      Duration without = percentile95(OpenTelemetry.noop().getTracer("pastry"));

      Exports receiving = new Exports(OtlpExports.PAYMENTS_TOKEN);
      Duration withFoundry = receiving.measure();
      Exports switchedOff = new Exports(PAUSED_TOKEN);
      Duration withReceptionOff = switchedOff.measure();

      assertTrue(withFoundry.compareTo(without.plus(TOLERANCE)) <= 0, withFoundry + " against " + without);
      assertTrue(withReceptionOff.compareTo(without.plus(TOLERANCE)) <= 0, withReceptionOff + " against " + without);
      assertEquals(List.of(true), receiving.results().stream().distinct().toList());
      assertEquals(List.of(false), switchedOff.results().stream().distinct().toList());
      JsonPath listener = given().get("/api/traffic").then().statusCode(200).extract().jsonPath();
      assertEquals(List.of(true, 0), List.of(listener.getBoolean("switchedOff"), listener.getInt("exchanges")));
   }

   // AC-03 — Collecte coupée sans effet: Foundry itself answers the
   // switched-off team space's Collector at once, never holding its exports
   @Test
   void AC03_foundryAnswersTheExportsOfASwitchedOffTeamSpaceQuickly() {
      byte[] session = OtlpExports.session();
      // Warm-up, not measured: the first calls pay for class loading, the JIT and
      // the first connections of both clients, which says nothing of Foundry's
      // answer.
      for (int index = 0; index < 5; index++) {
         OtlpExports.export(receiver.port(), PAUSED_TOKEN, session);
         GrpcExports.export(vertx, receiver.grpcPort(), PAUSED_TOKEN, GrpcExports.framed(session));
      }
      List<Long> answered = new ArrayList<>();
      for (int index = 0; index < 20; index++) {
         long start = System.nanoTime();
         assertEquals(503, OtlpExports.export(receiver.port(), PAUSED_TOKEN, session).statusCode());
         answered.add(System.nanoTime() - start);
         start = System.nanoTime();
         assertEquals(GrpcExports.UNAVAILABLE,
               GrpcExports.export(vertx, receiver.grpcPort(), PAUSED_TOKEN, GrpcExports.framed(session)).grpcStatus());
         answered.add(System.nanoTime() - start);
      }
      answered.sort(Long::compare);
      Duration percentile95 = Duration.ofNanos(answered.get(answered.size() * 95 / 100));
      assertTrue(percentile95.compareTo(TOLERANCE) < 0, "p95 of Foundry's refusals: " + percentile95);
   }

   /**
    * The application's exports to Foundry with one token, through the SDK's batch
    * processor, and the result of each.
    */
   private final class Exports {
      private final String token;
      private final List<Boolean> results = new CopyOnWriteArrayList<>();

      Exports(String token) {
         this.token = token;
      }

      Duration measure() throws Exception {
         SpanExporter grpc = OtlpGrpcSpanExporter.builder().setEndpoint("http://localhost:" + receiver.grpcPort())
               .addHeader("x-foundry-token", token).setRetryPolicy(null).setTimeout(Duration.ofSeconds(10)).build();
         SpanExporter recorded = new Recorded(grpc, results);
         try (SdkTracerProvider provider = SdkTracerProvider.builder()
               .addSpanProcessor(BatchSpanProcessor.builder(recorded).setScheduleDelay(Duration.ofMillis(50)).build())
               .build()) {
            Duration measured = percentile95(provider.get("pastry"));
            provider.forceFlush().join(30, TimeUnit.SECONDS);
            return measured;
         }
      }

      List<Boolean> results() {
         return results;
      }
   }

   /** An exporter that records whether each export succeeded. */
   private record Recorded(SpanExporter delegate, List<Boolean> results) implements SpanExporter {
      @Override
      public CompletableResultCode export(Collection<SpanData> spans) {
         CompletableResultCode result = delegate.export(spans);
         result.whenComplete(() -> results.add(result.isSuccess()));
         return result;
      }

      @Override
      public CompletableResultCode flush() {
         return delegate.flush();
      }

      @Override
      public CompletableResultCode shutdown() {
         return delegate.shutdown();
      }
   }

   /**
    * The 95th percentile of the response times of {@value #REQUESTS} reads of the
    * application, each traced as an HTTP server span by this tracer.
    */
   private static Duration percentile95(Tracer tracer) throws IOException, InterruptedException {
      HttpServer application = HttpServer.create(new InetSocketAddress("localhost", 0), 0);
      application.createContext("/pastry/Eclair", exchange -> {
         Span span = tracer.spanBuilder("GET /pastry/{name}").setSpanKind(SpanKind.SERVER)
               .setAttribute("http.request.method", "GET").setAttribute("url.path", "/pastry/Eclair-innocuity")
               .setAttribute("http.response.status_code", 200L).startSpan();
         byte[] body = "{\"name\":\"Eclair\",\"price\":3.2}".getBytes(StandardCharsets.UTF_8);
         span.setAttribute("http.response.body.content", new String(body, StandardCharsets.UTF_8));
         exchange.sendResponseHeaders(200, body.length);
         try (OutputStream out = exchange.getResponseBody()) {
            out.write(body);
         }
         span.end();
      });
      application.start();
      try (HttpClient client = HttpClient.newHttpClient()) {
         HttpRequest read = HttpRequest
               .newBuilder(URI.create("http://localhost:" + application.getAddress().getPort() + "/pastry/Eclair"))
               .build();
         List<Long> nanoseconds = new ArrayList<>();
         for (int index = 0; index < REQUESTS; index++) {
            long start = System.nanoTime();
            HttpResponse<String> answer = client.send(read, HttpResponse.BodyHandlers.ofString());
            nanoseconds.add(System.nanoTime() - start);
            assertEquals(200, answer.statusCode());
         }
         nanoseconds.sort(Long::compare);
         return Duration.ofNanos(nanoseconds.get(REQUESTS * 95 / 100));
      } finally {
         application.stop(0);
      }
   }
}
