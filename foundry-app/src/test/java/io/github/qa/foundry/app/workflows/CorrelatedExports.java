package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.URISyntaxException;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;

/**
 * What a team's Collector exports for the workflows from traffic (E3.1, §14
 * H9): sessions of calls of Order API 1.3, their calls interleaved as
 * concurrent users make them, each session with its own order and payment ids
 * and either its own {@code x-correlation-id} (each call its own trace) or,
 * without header, one trace for all its calls. Sent to the OTLP receiver as
 * HTTP/JSON with the team's token; waits until the team space keeps them.
 */
final class CorrelatedExports {
   static final String CONTRACT = "reference/arazzo-order-flow/order-api-1.3.yaml";
   static final List<String> JOURNEY = List.of("POST /orders", "POST /orders/{orderId}/payments",
         "GET /orders/{orderId}", "GET /payments/{paymentId}");

   private final int port;
   private final String token;
   private int calls;

   CorrelatedExports(int port, String token) {
      this.port = port;
      this.token = token;
   }

   /**
    * Exports the sessions numbered from {@code first}, {@code count} of them,
    * correlated by their header or by their trace only, then waits at most 5 s
    * until the team space keeps them.
    */
   void sessions(int first, int count, boolean correlated, List<String> operations) throws InterruptedException {
      int before = kept();
      List<String> spans = new ArrayList<>();
      for (String operation : operations) {
         for (int session = first; session < first + count; session++) {
            spans.add(span(session, ++calls, correlated, operation));
         }
      }
      String export = """
            {"resourceSpans":[{"resource":{"attributes":[{"key":"service.name","value":{"stringValue":"order-api"}}]},
            "scopeSpans":[{"spans":[%s]}]}]}""".formatted(String.join(",", spans));
      HttpResponse<String> answer = send(export);
      assertEquals(200, answer.statusCode(), answer.body());
      Instant deadline = Instant.now().plusSeconds(5);
      while (kept() < before + spans.size() && Instant.now().isBefore(deadline)) {
         Thread.sleep(20);
      }
   }

   private static String span(int session, int call, boolean correlated, String operation) {
      String order = "ORD-%05d".formatted(7000 + session);
      String payment = "PAY-%05d".formatted(9000 + session);
      String[] line = operation.split(" ", 2);
      String path = line[1].replace("{orderId}", order).replace("{paymentId}", payment);
      String header = correlated
            ? "{\"key\":\"http.request.header.x-correlation-id\",\"value\":{\"stringValue\":\"journey-%04d-c0ffee\"}},"
                  .formatted(session)
            : "";
      long trace = correlated ? 0xdef000000L + call : 0xabc000L + session;
      return """
            {"traceId":"%032x","spanId":"%016x","name":"%s","kind":2,"attributes":[%s
            {"key":"http.request.method","value":{"stringValue":"%s"}},
            {"key":"url.path","value":{"stringValue":"%s"}},
            {"key":"http.response.status_code","value":{"intValue":"%s"}},
            {"key":"http.response.header.content-type","value":{"stringValue":"application/json"}},
            {"key":"http.response.body.content","value":{"stringValue":"{\\"id\\":\\"%s\\"}"}}]}""".formatted(trace,
            call, operation, header, line[0], path, line[0].equals("POST") ? "201" : "200",
            path.contains("payments") ? payment : order);
   }

   private HttpResponse<String> send(String export) {
      HttpRequest request = HttpRequest.newBuilder(URI.create("http://localhost:" + port + "/v1/traces"))
            .timeout(Duration.ofSeconds(30)).header("Content-Type", "application/json").header("x-foundry-token", token)
            .POST(HttpRequest.BodyPublishers.ofString(export, StandardCharsets.UTF_8)).build();
      try (HttpClient client = HttpClient.newBuilder().version(HttpClient.Version.HTTP_1_1).build()) {
         return client.send(request, HttpResponse.BodyHandlers.ofString());
      } catch (IOException unreachable) {
         throw new UncheckedIOException(unreachable);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(interrupted);
      }
   }

   private static int kept() {
      return given().get("/api/traffic/exchanges").then().statusCode(200).extract().path("size()");
   }

   static Path resource(String name) {
      try {
         return Path.of(CorrelatedExports.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
