package io.github.qa.foundry.app.preview;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of S1_Claire voit les fichiers, le diff, la raison et
 * l'algorithme de chaque changement: through the real HTTP resource, the use
 * case PreviewDelivery, the in-memory proposal store and the real gateway
 * DeliveryChecks of foundry-app.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DeliveryPreviewWalkingSkeletonIT {
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";

   // Walking skeleton of S1_Claire voit les fichiers, le diff, la raison et
   // l'algorithme de chaque changement
   @Test
   void walkingSkeleton_claireOpensThePreviewOfAGeneratedProposal() {
      String proposalId = given()
            .accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");

      given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/preview", proposalId).then().statusCode(200).contentType("application/json")
            .body("files", hasSize(1)).body("files[0].path", equalTo(EXAMPLES_FILE)).body("checks.checks", hasSize(5));
   }
}
