package io.github.qa.foundry.app.microcks;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.nio.charset.StandardCharsets;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * Story #197 (EP-008-S02): at step 2 of Generate the contract may be an API
 * imported in Microcks (Order API 1.3, common), sent by its {@code name} and
 * {@code version} in place of a file, both to check a feature file and to
 * generate from it; read from a real Microcks in a container
 * ({@link MicrocksHolder}). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "lina", roles = "payments-team")
class MicrocksScenariosApiIT {
   private static final byte[] FEATURE = ("Feature: Commandes\n\n  @operation:GET_/orders/{id}\n"
         + "  Scenario: Consulter une commande\n    When Lina consulte une commande\n")
         .getBytes(StandardCharsets.UTF_8);

   @BeforeAll
   static void importTheContracts() {
      ImportedContracts.microcks();
   }

   @Test
   void aFeatureFileIsCheckedAgainstAnApiImportedInMicrocks() {
      given().accept(ContentType.JSON).multiPart("name", "Order API").multiPart("version", "1.3")
            .multiPart("feature", "orders.feature", FEATURE, "text/plain").when().post("/api/proposals/scenarios/check")
            .then().statusCode(200).body("path", equalTo("orders.feature")).body("scenarios", equalTo(1))
            .body("linkedOperations", equalTo(1));
   }

   @Test
   void theScenariosGenerateFromAnApiImportedInMicrocks() {
      given().accept(ContentType.JSON).multiPart("name", "Order API").multiPart("version", "1.3")
            .multiPart("features", "orders.feature", FEATURE, "text/plain").when().post("/api/proposals/scenarios")
            .then().statusCode(201).body("proposal.apiName", equalTo("Order API"))
            .body("proposal.items.scenario.reference", hasItem("orders.feature#consulter-une-commande"));
   }

   @Test
   void anApiMicrocksDoesNotHoldIsRefusedByName() {
      given().accept(ContentType.JSON).multiPart("name", "Shipping API").multiPart("version", "4.0")
            .multiPart("feature", "orders.feature", FEATURE, "text/plain").when().post("/api/proposals/scenarios/check")
            .then().statusCode(404).body("reason", equalTo("ImportedApiNotFound"));
   }
}
