package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.traffic.OtlpReceiver;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import jakarta.inject.Inject;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.URISyntaxException;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;

/**
 * The links a workflow chains when the contract declares none (E3.4, E3.7),
 * through the HTTP resource with the real adapters: the OTLP receiver keeps 18
 * creations of the journeys team whose response carries
 * {@code Location: /orders/ORD-104233}, the {@code links.yaml} of its
 * {@code .foundry/dictionaries/} is read from the file system, the reference
 * Order API 1.3 without links by swagger-parser, and the link deduced from
 * traffic is added to the contract's text by the YAML editor, 6 lines, every
 * other line as written. The Gherkin scenarios run at the use-case level in
 * foundry-application (workflow-links.feature).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
class ScenarioWorkflowLinksApiIT {
   private static final String DATASET = "reference/arazzo-links/";
   private static final String FEATURE = "features/order-flow.feature";
   private static final String JOURNEYS_TOKEN = "fdy_j0urn3y5j0urn3y5j0urn3y";
   private static final String READ = "workflows.workflows.find { it.workflowId == 'relire-la-commande-creee' }";
   private static final String PAYMENT = "workflows.workflows.find { it.workflowId == 'relire-le-paiement' }";

   @Inject
   OtlpReceiver receiver;

   private boolean exported;

   /**
    * Once, before the first test of the class, as Claire: the journeys team's
    * Collector exports the 18 creations, and the test waits until they are kept.
    */
   @BeforeEach
   void theTeamObservedEighteenCreations() throws InterruptedException {
      if (exported) {
         return;
      }
      String spans = IntStream.range(0, 18).mapToObj(ScenarioWorkflowLinksApiIT::creation)
            .collect(Collectors.joining(","));
      String export = """
            {"resourceSpans":[{"resource":{"attributes":[{"key":"service.name","value":{"stringValue":"order-api"}}]},
            "scopeSpans":[{"spans":[%s]}]}]}""".formatted(spans);
      HttpResponse<String> answer = send(export);
      assertEquals(200, answer.statusCode(), answer.body());
      awaitKept();
      exported = true;
   }

   // Walking skeleton of S12_Claire enchaîne la relecture de la commande créée
   // par le lien déduit de l'en-tête Location — AC-01
   @Test
   void S12_theReadingOfTheCreatedOrderIsChainedByTheLinkDeducedFromTheLocationHeader() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      assertEquals(Boolean.TRUE, answer.get(READ + ".built"), answer.prettify());
      assertEquals(List.of(Map.of("parameter", "orderId", "in", "path", "fromStep", "createOrder", "output", "orderId",
            "origin", "location")), answer.getList(READ + ".steps.find { it.stepId == 'getOrder' }.inputs"));
      assertEquals(List.of("POST /orders 201 GET /orders/{orderId} getOrder 18"), answer.getList(
            "workflows.deducedLinks.collect { it.operation + ' ' + it.status + ' ' + it.target + ' ' + it.targetId + ' ' + it.calls }"));
   }

   // S13_Claire enchaîne la relecture du paiement par le lien que son équipe
   // déclare dans son dictionnaire — AC-02
   @Test
   void S13_theReadingOfThePaymentIsChainedByTheLinkTheTeamDeclares() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      assertEquals(Boolean.TRUE, answer.get(PAYMENT + ".built"), answer.prettify());
      assertEquals(
            List.of(Map.of("name", "paymentId", "expression", "$response.body#/paymentId", "origin", "dictionary")),
            answer.getList(PAYMENT + ".steps.find { it.stepId == 'payOrder' }.outputs"));
   }

   // S14_L'ajout du lien déduit du trafic est proposé au contrat en patch
   // minimal, appliqué seulement après prévisualisation — AC-03
   @Test
   void S14_theLinkDeducedFromTrafficIsProposedAsASixLinePatchDownloadedOnlyAsPreviewed() {
      contract(upload(), "0".repeat(64)).then().statusCode(409).body("reason", equalTo("ContractLinksOutdated"));

      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      assertEquals(List.of(6, 0), List.of(answer.getInt("links.addedLines"), answer.getInt("links.removedLines")),
            answer.prettify());
      assertEquals("order-api-1.3.yaml", answer.getString("links.file"));
      String content = contract(upload(), answer.getString("links.digest")).then().statusCode(200)
            .header("Content-Disposition", equalTo("attachment; filename=\"order-api-1.3.yaml\"")).extract().asString();
      assertEquals(text(DATASET + "order-api-1.3.links.yaml"), content);
   }

   private static String creation(int index) {
      return """
            {"traceId":"%032x","spanId":"%016x","name":"POST /orders","kind":2,"attributes":[
            {"key":"http.request.method","value":{"stringValue":"POST"}},
            {"key":"url.path","value":{"stringValue":"/orders"}},
            {"key":"http.response.status_code","value":{"intValue":"201"}},
            {"key":"http.response.header.location","value":{"stringValue":"/orders/ORD-104233"}},
            {"key":"http.response.header.content-type","value":{"stringValue":"application/json"}},
            {"key":"http.response.body.content","value":{"stringValue":"{\\"id\\":\\"ORD-104233\\",\\"status\\":\\"CREATED\\"}"}}]}"""
            .formatted(index + 1, index + 1);
   }

   private HttpResponse<String> send(String export) {
      HttpRequest request = HttpRequest.newBuilder(URI.create("http://localhost:" + receiver.port() + "/v1/traces"))
            .timeout(Duration.ofSeconds(30)).header("Content-Type", "application/json")
            .header("x-foundry-token", JOURNEYS_TOKEN)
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

   /**
    * The receiver answers once an export is queued and keeps it right after: at
    * most 5 s until the team space's exchanges hold the 18 creations.
    */
   private static void awaitKept() throws InterruptedException {
      java.time.Instant deadline = java.time.Instant.now().plusSeconds(5);
      while (creationsKept() < 18 && java.time.Instant.now().isBefore(deadline)) {
         Thread.sleep(20);
      }
   }

   private static int creationsKept() {
      return given().get("/api/traffic/exchanges").then().statusCode(200).extract()
            .path("findAll { it.path == '/orders' }.size()");
   }

   private static io.restassured.response.Response build(RequestSpecification request) {
      return request.accept(ContentType.JSON).when().post("/api/workflows/scenarios");
   }

   private static io.restassured.response.Response contract(RequestSpecification request, String previewed) {
      return request.multiPart("previewed", previewed).when().post("/api/workflows/scenarios/contract");
   }

   private static RequestSpecification upload() {
      return given().header("Accept-Language", "fr")
            .multiPart("contract", resource(DATASET + "order-api-1.3.yaml").toFile(), "application/yaml")
            .multiPart("features", FEATURE, text(DATASET + FEATURE).getBytes(StandardCharsets.UTF_8), "text/plain")
            .multiPart("featurePaths", FEATURE);
   }

   private static String text(String name) {
      try {
         return Files.readString(resource(name));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static Path resource(String name) {
      try {
         return Path.of(ScenarioWorkflowLinksApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
