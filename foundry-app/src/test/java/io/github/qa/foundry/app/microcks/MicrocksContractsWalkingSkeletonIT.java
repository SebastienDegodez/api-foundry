package io.github.qa.foundry.app.microcks;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.hasSize;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of « Karim choisit Order API 1.3 importée dans Microcks et
 * Foundry affiche ses 6 opérations » (story #29 AC-01): Order API 1.3 imported
 * into a real Microcks in a container, listed by Foundry's HTTP resource and
 * inspected through the production wiring. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class MicrocksContractsWalkingSkeletonIT {

   @BeforeAll
   static void importTheContracts() {
      ImportedContracts.microcks();
   }

   // Walking skeleton of S1_Karim choisit Order API 1.3 importée dans Microcks et
   // Foundry affiche ses 6 opérations
   @Test
   void S1_karimChoosesOrderApi13ImportedInMicrocksAndSeesItsSixOperations() {
      given().get("/api/microcks/apis").then().statusCode(200).body("$", hasItem(Map.of("name", "Order API", "version",
            "1.3", "owners", List.of(), "common", true, "mine", false, "changeable", true, "labels", List.of())));

      given().get("/api/microcks/apis/{name}/{version}", "Order API", "1.3").then().statusCode(200)
            .body("apiName", equalTo("Order API")).body("apiVersion", equalTo("1.3")).body("operations", hasSize(6));
   }
}
