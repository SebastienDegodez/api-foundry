package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.testcontainers.Testcontainers;
import org.testcontainers.containers.GenericContainer;
import org.testcontainers.containers.wait.strategy.Wait;
import org.testcontainers.images.builder.Transferable;
import org.testcontainers.utility.DockerImageName;

/**
 * A standard OpenTelemetry Collector, configured only, exports to Foundry
 * (E2.1, E2.7; PRD §19, Sources, zone 4): the Collector of the OpenTelemetry
 * project in a container receives the recorded pastry session in the JSON
 * encoding of OTLP, drops the authorization header as the configuration of zone
 * 4 says, and exports it three times, as each team's Collector may, in the
 * three encodings of OTLP (E2.1, FR-201, AC-01): with its {@code otlphttp}
 * exporter in protobuf and in JSON, gzip, and with its {@code otlp} exporter in
 * gRPC, gzip, to Foundry's receiver with the token of payments-team read from
 * its environment; its pastry Baba is renamed, to tell it from the exports the
 * other tests send directly. Needs Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class CollectorExportIT {
   private static final DockerImageName COLLECTOR = DockerImageName.parse("otel/opentelemetry-collector:0.115.0");
   private static final String CONFIGURATION = """
         receivers:
           otlp:
             protocols:
               http:
                 endpoint: 0.0.0.0:4318
         processors:
           batch:
             send_batch_size: 2048
             send_batch_max_size: 2048
           attributes/mask:
             actions:
               - key: http.request.header.authorization
                 action: delete
         exporters:
           otlphttp/foundry:
             endpoint: http://host.testcontainers.internal:%1$d
             headers:
               x-foundry-token: ${env:FOUNDRY_TOKEN}
           otlphttp/json:
             endpoint: http://host.testcontainers.internal:%1$d
             encoding: json
             headers:
               x-foundry-token: ${env:FOUNDRY_TOKEN}
           otlp/grpc:
             endpoint: host.testcontainers.internal:%2$d
             tls:
               insecure: true
             headers:
               x-foundry-token: ${env:FOUNDRY_TOKEN}
         service:
           pipelines:
             traces:
               receivers: [otlp]
               processors: [attributes/mask, batch]
               exporters: [otlphttp/foundry, otlphttp/json, otlp/grpc]
         """;

   private static final String BABA = "/pastry/Baba";
   private static final String COLLECTED = "/pastry/Baba-through-the-collector";

   @Inject
   OtlpReceiver receiver;

   @Test
   void aStandardCollectorExportsThePastrySessionToFoundryWithTheTokenOfItsEnvironment() throws Exception {
      int before = exchanges();
      Testcontainers.exposeHostPorts(receiver.port(), receiver.grpcPort());
      try (GenericContainer<?> collector = new GenericContainer<>(COLLECTOR)
            .withCopyToContainer(Transferable.of(CONFIGURATION.formatted(receiver.port(), receiver.grpcPort())),
                  "/etc/otelcol/config.yaml")
            .withEnv("FOUNDRY_TOKEN", OtlpExports.PAYMENTS_TOKEN).withExposedPorts(4318)
            .waitingFor(Wait.forLogMessage(".*Everything is ready.*", 1))) {
         collector.start();

         HttpResponse<String> sent = HttpClient.newHttpClient().send(HttpRequest
               .newBuilder(
                     URI.create("http://" + collector.getHost() + ":" + collector.getMappedPort(4318) + "/v1/traces"))
               .header("Content-Type", "application/json")
               .POST(HttpRequest.BodyPublishers.ofString(OtlpExports.sessionJson().replace(BABA, COLLECTED))).build(),
               HttpResponse.BodyHandlers.ofString());
         assertEquals(200, sent.statusCode(), sent.body());

         assertEquals(before + 36, exchangesWithin(before + 36, Duration.ofSeconds(30)));
      }
      List<Map<String, Object>> collected = given().get("/api/traffic/exchanges").then().statusCode(200).extract()
            .jsonPath().getList("findAll { it.path == '" + COLLECTED + "' }");
      assertEquals(3, collected.size(), collected.toString());
      assertEquals(1, collected.stream().distinct().count(), collected.toString());
      assertEquals(Map.of("accept", "application/json"), collected.get(0).get("requestHeaders"));
   }

   private static int exchangesWithin(int expected, Duration timeout) throws InterruptedException {
      Instant deadline = Instant.now().plus(timeout);
      int count = exchanges();
      while (count < expected && Instant.now().isBefore(deadline)) {
         Thread.sleep(250);
         count = exchanges();
      }
      return count;
   }

   private static int exchanges() {
      return given().get("/api/traffic").then().statusCode(200).extract().path("exchanges");
   }
}
