package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import io.restassured.specification.RequestSpecification;
import java.io.File;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * Each call of « Place and pay an order » is one Microcks serves with the
 * example its step was given (E3.8, PRD §5): the APIExamples file Foundry
 * proposes for the steps no accepted example covers is imported into the shared
 * containerised Microcks ({@link MicrocksHolder}) with Order API 1.3, then each
 * step's call, with the identifier the earlier steps propagate, is answered
 * with that step's example: the accepted one for the creation and the payment,
 * the designed one for the two reads. Needs Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
class ArazzoExamplesMicrocksIT {
   private static final String DATASET = "reference/arazzo-examples/";
   private static final String CONTRACT = DATASET + "order-api-1.3.yaml";
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();

   @Test
   void microcksServesEachStepTheExampleItWasGiven() throws IOException {
      JsonPath answer = given().header("Accept-Language", "en")
            .multiPart("contract", resource(CONTRACT), "application/yaml")
            .multiPart("arazzo", resource(DATASET + "place-and-pay-an-order.arazzo.yaml"), "application/yaml")
            .post("/api/workflows/arazzo-examples").then().statusCode(201).extract().jsonPath();
      String examplesFile = answer.getString("proposal.files[0].content");
      JsonNode designed = YAML.readTree(examplesFile).path("operations");
      JsonNode contract = YAML.readTree(Files.readString(resource(CONTRACT).toPath(), StandardCharsets.UTF_8))
            .path("paths");

      SharedMicrocks microcks = imported(answer.getString("proposal.files[0].path"), examplesFile);

      assertEquals(accepted(contract, "/orders", "post", "201", "commande-creee"),
            served(microcks, "createOrder", "{\"reference\":\"ORD-104233\"}").post("/orders"));
      assertEquals(accepted(contract, "/orders/{orderId}/payments", "post", "201", "paiement-accepte"),
            served(microcks, "payOrder", "{\"amount\":42.5}").post("/orders/ORD-104233/payments"));
      JsonNode order = response(designed, "GET /orders/{orderId}", "arazzo place-and-pay-an-order getOrder");
      assertEquals(order, served(microcks, "getOrder", null).get("/orders/ORD-104233"));
      assertEquals("ORD-104233 PAID", order.path("id").asString() + " " + order.path("status").asString());
      assertEquals(response(designed, "GET /payments/{paymentId}", "arazzo place-and-pay-an-order getPayment"),
            served(microcks, "getPayment", null).get("/payments/PAY-5531"));
   }

   /** The call of one step, its answer read as JSON once Microcks served it. */
   private static Call served(SharedMicrocks microcks, String step, String body) {
      RequestSpecification request = given().urlEncodingEnabled(false)
            .baseUri(microcks.getRestMockEndpoint("Order API", "1.3").replace(" ", "+")).accept(ContentType.JSON);
      if (body != null) {
         request.contentType(ContentType.JSON).body(body);
      }
      return new Call(step, request);
   }

   private static JsonNode accepted(JsonNode paths, String path, String method, String status, String example) {
      return paths.path(path).path(method).path("responses").path(status).path("content").path("application/json")
            .path("examples").path(example).path("value");
   }

   private static JsonNode response(JsonNode operations, String operation, String example) {
      JsonNode written = operations.path(operation).path(example).path("response").path("body");
      return written.isString() ? JSON.readTree(written.asString()) : JSON.readTree(written.toString());
   }

   private static SharedMicrocks imported(String path, String examplesFile) {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      try {
         Path folder = Files.createTempDirectory("arazzo-examples");
         Path examples = Files.writeString(folder.resolve(Path.of(path).getFileName()), examplesFile,
               StandardCharsets.UTF_8);
         microcks.importAsMainArtifact(resource(CONTRACT));
         microcks.importAsSecondaryArtifact(examples.toFile());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (Exception e) {
         throw new IllegalStateException("import into Microcks", e);
      }
      return microcks;
   }

   private static File resource(String name) {
      try {
         return Path.of(ArazzoExamplesMicrocksIT.class.getClassLoader().getResource(name).toURI()).toFile();
      } catch (URISyntaxException unreadable) {
         throw new IllegalStateException(unreadable);
      }
   }

   /** One step's request to the Microcks mock of Order API 1.3. */
   private record Call(String step, RequestSpecification request) {
      JsonNode get(String path) {
         return answered(request.get(path), path);
      }

      JsonNode post(String path) {
         return answered(request.post(path), path);
      }

      private JsonNode answered(Response response, String path) {
         assertEquals(2, response.statusCode() / 100, step + " at " + path + ": " + response.asString());
         return JSON.readTree(response.asString());
      }
   }
}
