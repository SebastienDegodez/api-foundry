package io.github.qa.foundry.app.decisions;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.util.Map;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class DecisionJournalWalkingSkeletonIT {

   // Walking skeleton of S1_Claire voit dans le journal le rejet de Karim avec
   // son motif
   @Test
   void S1_walkingSkeleton_journalShowsKarimsRejectionWithItsReason() {
      String proposalId = given()
            .accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "GET /pastry", "itemName", "nominal", "reason", "doublon")).when()
            .post("/api/proposals/{id}/items/reject", proposalId).then().statusCode(200);

      given().accept(ContentType.JSON).queryParam("proposal", proposalId).when().get("/api/decisions").then()
            .statusCode(200).contentType(ContentType.JSON).body("entries", hasSize(1))
            .body("entries[0].reviewer", equalTo("karim")).body("entries[0].decision", equalTo("rejected"))
            .body("entries[0].reason", equalTo("doublon"));
   }
}
