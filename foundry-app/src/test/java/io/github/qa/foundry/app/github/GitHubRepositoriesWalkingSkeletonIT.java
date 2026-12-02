package io.github.qa.foundry.app.github;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of the GitHub contract source (E1.1): through the HTTP
 * resource, the use case and the GitHub adapter, against GitHub simulated by
 * Microcks in a container. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class GitHubRepositoriesWalkingSkeletonIT {
   // Walking skeleton of S1_Karim déclare le contrat openapi.yaml de
   // payments/order-api comme source et Foundry affiche ses opérations
   @Test
   void S1_theContractOnMainOfPaymentsOrderApiShowsItsSixOperations() {
      given().accept(ContentType.JSON).queryParam("repository", "payments/order-api").queryParam("branch", "main")
            .queryParam("path", "openapi.yaml").when().get("/api/repositories/contract").then().statusCode(200)
            .body("apiName", equalTo("Order API")).body("apiVersion", equalTo("1.3")).body("operations", hasSize(6));
   }
}
