package io.github.qa.foundry.app.microcks;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsInAnyOrder;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * Story #29 through the HTTP resources, against a real Microcks in a container
 * ({@link MicrocksHolder}): the generation starts from the contract chosen in
 * Microcks (AC-01); with Microcks stopped, Foundry says « Microcks indisponible
 * » and an uploaded contract stays usable (AC-02). The Gherkin scenarios run at
 * the use-case level in foundry-application (microcks-contracts.feature). Needs
 * Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class MicrocksContractsApiIT {
   private static final List<String> ORDER_OPERATIONS = List.of("POST /orders", "GET /orders", "GET /orders/{id}",
         "PUT /orders/{id}", "DELETE /orders/{id}", "POST /orders/{id}/cancel");

   @BeforeAll
   static void importTheContracts() {
      ImportedContracts.microcks();
   }

   // Walking skeleton of S1_Karim choisit Order API 1.3 importée dans Microcks et
   // Foundry affiche ses 6 opérations — AC-01: Foundry shows its operations and
   // the generation starts from this contract
   @Test
   void S1_theGenerationStartsFromTheContractChosenInMicrocks() {
      given().get("/api/microcks/apis").then().statusCode(200).body("$", hasItem(Map.of("name", "Order API", "version",
            "1.3", "owners", List.of(), "common", true, "mine", false, "changeable", true, "labels", List.of())));

      given().get("/api/microcks/apis/{name}/{version}", "Order API", "1.3").then().statusCode(200)
            .body("apiName", equalTo("Order API")).body("apiVersion", equalTo("1.3"))
            .body("operations", containsInAnyOrder(ORDER_OPERATIONS.toArray()));

      given().multiPart("name", "Order API").multiPart("version", "1.3").multiPart("technique", "nominal")
            .post("/api/proposals/microcks").then().statusCode(201)
            .body("files[0].path", equalTo("examples/order-api-1.3.examples.yaml"))
            .body("items.operation", containsInAnyOrder(ORDER_OPERATIONS.toArray()));
   }

   // S2_Karim apprend que Microcks est indisponible et garde ses autres contrats —
   // AC-02: a message says Microcks is unavailable, the other contracts stay
   // offered
   @Test
   void S2_microcksStoppedIsReportedAndAnUploadedContractStaysUsable() {
      MicrocksHolder.pause();
      try {
         given().header("Accept-Language", "fr").get("/api/microcks/apis").then().statusCode(503)
               .body("reason", equalTo("MicrocksUnavailable")).body("message", equalTo("Microcks indisponible"));

         given().multiPart("contract", ReferenceDatasets.path(ImportedContracts.ORDER_CONTRACT).toFile())
               .post("/api/contracts").then().statusCode(200).body("apiName", equalTo("Order API"))
               .body("operations", containsInAnyOrder(ORDER_OPERATIONS.toArray()));
      } finally {
         MicrocksHolder.resume();
      }
   }

   // An API Microcks does not hold is refused, named in the message
   @Test
   void anApiMicrocksDoesNotHoldIsRefused() {
      given().get("/api/microcks/apis/{name}/{version}", "Shipping API", "4.0").then().statusCode(404)
            .body("reason", equalTo("ImportedApiNotFound"))
            .body("message", equalTo("no API Shipping API 4.0 imported in Microcks"));
   }
}
