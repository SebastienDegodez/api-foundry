package io.github.qa.foundry.app.health;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import org.junit.jupiter.api.Test;

/**
 * AC-01 (NFR-005), inside the process: the web page answers a team member and
 * the probes the chart gives Kubernetes report Foundry up on its own, with no
 * Microcks and no GitHub App key configured. The install through the chart and
 * the ingress is proven by foundry-app/src/test/kind/install-test.sh.
 */
@QuarkusTest
class ProbesWalkingSkeletonIT {

   // Walking skeleton of S1_Nadia installe Foundry par le chart et l'IHM répond
   // par l'ingress
   @Test
   @TestSecurity(user = "nadia", roles = "payments-team")
   void S1_walkingSkeleton_thePageAnswersAndFoundryIsLiveAndReady() {
      given().get("/").then().statusCode(200);
      given().get("/q/health/live").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/q/health/ready").then().statusCode(200).body("status", equalTo("UP"));
   }

   // Kubernetes calls the probes without any token (story #32 keeps them public)
   @Test
   void theProbesAnswerWithoutAnIdentityWhileThePageRequiresOne() {
      given().get("/q/health/started").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/q/health/live").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/q/health/ready").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/q/health").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/").then().statusCode(401);
   }
}
