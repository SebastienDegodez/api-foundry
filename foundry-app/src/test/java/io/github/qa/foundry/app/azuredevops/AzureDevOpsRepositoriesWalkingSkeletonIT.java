package io.github.qa.foundry.app.azuredevops;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of the Azure DevOps contract source (E1.1): through the HTTP
 * resource with {@code forge=azure-devops}, the use case, the routing by forge
 * and the Azure DevOps adapter, against Azure DevOps simulated by Microcks in a
 * container. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AzureDevOpsSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class AzureDevOpsRepositoriesWalkingSkeletonIT {
   // Walking skeleton of S1_Karim déclare le contrat openapi.yaml du dépôt Azure
   // DevOps order-api comme source et Foundry affiche ses opérations
   @Test
   void S1_theContractOnMainOfContosoPaymentsOrderApiShowsItsSixOperations() {
      given().accept(ContentType.JSON).queryParam("forge", "azure-devops")
            .queryParam("repository", "contoso/Payments/order-api").queryParam("branch", "main")
            .queryParam("path", "openapi.yaml").when().get("/api/repositories/contract").then().statusCode(200)
            .body("apiName", equalTo("Order API")).body("apiVersion", equalTo("1.3")).body("operations", hasSize(6));
   }
}
