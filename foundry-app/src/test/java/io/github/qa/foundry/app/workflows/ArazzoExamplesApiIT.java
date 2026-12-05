package io.github.qa.foundry.app.workflows;

import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The examples of an existing Arazzo through the HTTP resource, with the real
 * adapters (E3.8): the bounded Jackson reading of the reference Arazzo
 * documents after the {@code arazzo-1.1} check, the swagger-parser readings of
 * Order API 1.3 through {@code LocalOpenApi}, the seed of the journeys-team
 * space, the APIExamples writer and the proposal. The reference contract of
 * {@code arazzo-examples} holds the accepted examples of the creation and the
 * payment only; that of {@code arazzo-order-flow} holds one for every step.
 * Microcks 1.16 imports no Arazzo: the document is only read. The Gherkin
 * scenarios run at the use-case level in foundry-application
 * (arazzo-examples.feature). {@code POST /api/workflows/arazzo-examples},
 * multipart {@code contract} and {@code arazzo}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
class ArazzoExamplesApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final String DATASET = "reference/arazzo-examples/";
   private static final String STEP = "examples.workflows[0].steps.find { it.stepId == '%s' }";

   // S1_Chaque étape de « Place and pay an order » reçoit un exemple, ORD-104233
   // propagé de la création aux relectures — AC-01
   @Test
   void S1_eachStepOfPlaceAndPayAnOrderReceivesAnExampleTheOrderPropagated() {
      JsonPath answer = complete(DATASET + "order-api-1.3.yaml", DATASET + "place-and-pay-an-order.arazzo.yaml").then()
            .statusCode(201).extract().jsonPath();

      assertEquals(
            List.of(List.of("createOrder", "POST /orders", "commande-creee", "reused"),
                  List.of("payOrder", "POST /orders/{orderId}/payments", "paiement-accepte", "reused"),
                  List.of("getOrder", "GET /orders/{orderId}", "arazzo place-and-pay-an-order getOrder", "designed"),
                  List.of("getPayment", "GET /payments/{paymentId}", "arazzo place-and-pay-an-order getPayment",
                        "designed")),
            answer.getList("examples.workflows[0].steps.collect { [it.stepId, it.operation, it.example, it.reuse] }"),
            answer.prettify());
      assertEquals(List.of(
            Map.of("parameter", "orderId", "expression", "$steps.createOrder.outputs.orderId", "value", "ORD-104233")),
            answer.getList(STEP.formatted("getOrder") + ".values"));
      assertEquals("PAY-5531", answer.getString(STEP.formatted("getPayment") + ".values[0].value"));
      assertEquals(List.of("arazzo", "arazzo"), answer.getList("proposal.items.technique"));
      String file = answer.getString("proposal.files[0].content");
      assertTrue(file.contains("ORD-104233") && file.contains("PAY-5531") && file.contains("PAID"), file);
   }

   // S2_Une étape vers cancelOrder, absente d'Order API 1.3, est signalée — AC-02
   @Test
   void S2_theStepOnCancelOrderAbsentFromOrderApiIsFlagged() {
      JsonPath answer = complete(DATASET + "order-api-1.3.yaml", DATASET + "cancel-an-order.arazzo.yaml").then()
            .statusCode(201).extract().jsonPath();

      assertEquals(Map.of("flag", "NoOperation", "detail", "cancelOrder", "example", ""),
            answer.getMap(STEP.formatted("cancelOrder") + ".subMap('flag', 'detail', 'example')"));
      assertEquals("ORD-104233", answer.getString(STEP.formatted("getOrder") + ".values[0].value"));
   }

   // S3_Une étape déjà couverte par un exemple accepté le réutilise, sans le
   // dupliquer — AC-03
   @Test
   void S3_stepsTheContractAlreadyCoversReuseTheirExamplesAndNothingIsProposed() {
      JsonPath answer = complete("reference/arazzo-order-flow/order-api-1.3.yaml",
            DATASET + "place-and-pay-an-order.arazzo.yaml").then().statusCode(200).extract().jsonPath();

      assertEquals(List.of("commande-creee", "paiement-accepte", "commande-payee", "paiement-lu"),
            answer.getList("examples.workflows[0].steps.example"));
      assertEquals(List.of("reused"), answer.getList("examples.workflows[0].steps.reuse").stream().distinct().toList());
      assertEquals(Boolean.FALSE, answer.get("examples.submitted"));
      assertNull(answer.get("proposal"));
   }

   // A hostile or missing document is refused, never a server error (§11 Données)
   @Test
   void aMissingOrHostileArazzoDocumentIsRefusedNeverAServerError() {
      given().multiPart("contract", resource(DATASET + "order-api-1.3.yaml").toFile(), "application/yaml")
            .post("/api/workflows/arazzo-examples").then().statusCode(400).body("reason", equalTo("ArazzoFileMissing"));
      refused("arazzo: [".getBytes(StandardCharsets.UTF_8));
      refused(("a: ".repeat(60) + "b").getBytes(StandardCharsets.UTF_8));
      refused(new byte[]{'a', 'r', (byte) 0xE9, (byte) 0xFF});
      refused(("#" + "x".repeat(ArazzoUpload.LARGEST)).getBytes(StandardCharsets.UTF_8));
      refused("""
            arazzo: 1.1.0
            info: {title: t, version: 1.0.0}
            sourceDescriptions: [{name: order-api, url: 'file:///etc/passwd'}]
            workflows:
              - workflowId: w
                steps:
                  - stepId: s
                    operationId: getOrder
                    parameters: [{name: orderId, in: path, value: $steps.unknown.outputs.id}]
            """.getBytes(StandardCharsets.UTF_8));
      given().header("Accept-Language", "en")
            .multiPart("contract", resource(DATASET + "order-api-1.3.yaml").toFile(), "application/yaml")
            .multiPart("arazzo", "short-path.arazzo.yaml", """
                  arazzo: 1.1.0
                  info: {title: t, version: 1.0.0}
                  sourceDescriptions: [{name: order-api, url: ../order-api-1.3.yaml}]
                  workflows:
                    - workflowId: w
                      steps:
                        - {stepId: s, operationPath: x}
                  """.getBytes(StandardCharsets.UTF_8), "application/yaml").post("/api/workflows/arazzo-examples")
            .then().statusCode(200).body("examples.workflows[0].steps[0].flag", equalTo("NoOperation"));
   }

   private static void refused(byte[] arazzo) {
      given().header("Accept-Language", "en")
            .multiPart("contract", resource(DATASET + "order-api-1.3.yaml").toFile(), "application/yaml")
            .multiPart("arazzo", "hostile.arazzo.yaml", arazzo, "application/yaml")
            .post("/api/workflows/arazzo-examples").then().statusCode(422).body("reason", equalTo("ArazzoNotReadable"));
   }

   private static Response complete(String contract, String arazzo) {
      return given().header("Accept-Language", "en")
            .multiPart("contract", resource(contract).toFile(), "application/yaml")
            .multiPart("arazzo", resource(arazzo).toFile(), "application/yaml").post("/api/workflows/arazzo-examples");
   }

   private static Path resource(String name) {
      try {
         return Path.of(ArazzoExamplesApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException unreadable) {
         throw new IllegalStateException(unreadable);
      }
   }

   // E5.4: the CLI gives the same steps their examples and submits the same
   // proposal
   @Test
   void theCliGivesTheStepsTheirExamplesAndSubmitsTheProposal() {
      FoundryCliRun run = FoundryCliRun.of(index, "workflows", "--arazzo",
            resource(DATASET + "place-and-pay-an-order.arazzo.yaml").toString(), "--contract",
            resource(DATASET + "order-api-1.3.yaml").toString());

      assertEquals(0, run.exitCode(), run.errors());
      assertTrue(
            run.output().startsWith("place-and-pay-an-order\n  1. createOrder  POST /orders  commande-creee  reused\n"),
            run.output());
      assertTrue(run.output().lines().anyMatch(
            line -> line.matches("Proposal .+ submitted: foundry review list " + "--proposal .+")), run.output());
   }

}
