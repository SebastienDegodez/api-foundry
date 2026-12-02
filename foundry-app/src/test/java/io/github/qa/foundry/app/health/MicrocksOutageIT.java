package io.github.qa.foundry.app.health;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import org.junit.jupiter.api.Test;

/**
 * AC-03 (NFR-003): with Microcks stopped while Foundry runs, Foundry stays live
 * and ready and reports Microcks unreachable; once Microcks is back, Foundry
 * reports it reachable again without restarting.
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
class MicrocksOutageIT {

   // S3_Microcks arrêté puis relancé : Foundry reste disponible et signale
   // Microcks injoignable
   @Test
   @TestSecurity(user = "nadia", roles = "payments-team")
   void S3_foundryStaysAvailableAndReportsMicrocksUnreachableWhileItIsStopped() {
      given().get("/q/health/well").then().statusCode(200).body("checks.find { it.name == 'microcks' }.status",
            equalTo("UP"));

      MicrocksHolder.pause();
      try {
         given().get("/q/health/live").then().statusCode(200).body("status", equalTo("UP"));
         given().get("/q/health/ready").then().statusCode(200).body("status", equalTo("UP"));
         given().get("/").then().statusCode(200);
         given().get("/q/health/well").then().statusCode(503)
               .body("checks.find { it.name == 'microcks' }.status", equalTo("DOWN"))
               .body("checks.find { it.name == 'microcks' }.data.reason", equalTo("unreachable"));
      } finally {
         MicrocksHolder.resume();
      }

      given().get("/q/health/well").then().statusCode(200).body("checks.find { it.name == 'microcks' }.status",
            equalTo("UP"));
   }
}
