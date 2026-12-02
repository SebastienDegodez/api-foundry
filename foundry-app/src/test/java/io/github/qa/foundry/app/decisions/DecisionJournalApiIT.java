package io.github.qa.foundry.app.decisions;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.hasItem;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The decision journal through HTTP (E1.13, PRD §11 Audit): the signed-in user
 * is the reviewer, the journal is filtered on a proposal and points at the
 * archive once the proposal is approved, and a proposal without decision has no
 * entry.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DecisionJournalApiIT {
   @Test
   void acceptationsOfAnApprovedProposalPointAtItsArchive() {
      String proposalId = generate();
      List<Map<String, String>> items = given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId)
            .then().statusCode(200).extract().jsonPath()
            .getList("items.collect { [operation: it.operation, itemName: it.itemName] }");
      items.forEach(item -> given().accept(ContentType.JSON).contentType(ContentType.JSON).body(item).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(200));
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposalId).then().statusCode(200);

      journal(proposalId).body("entries", hasSize(items.size())).body("entries.reviewer", everyItem(equalTo("claire")))
            .body("entries.decision", everyItem(equalTo("accepted")))
            .body("entries.proposalId", everyItem(equalTo(proposalId)))
            .body("entries.delivery.archiveName", everyItem(equalTo("api-pastry-2.0-examples.zip")))
            .body("entries.delivery.href", everyItem(equalTo("/api/proposals/" + proposalId + "/archive")));
   }

   @Test
   void aProposalWithoutDecisionHasNoEntry() {
      String decided = generate();
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "GET /pastry", "itemName", "nominal", "reason", "doublon")).when()
            .post("/api/proposals/{id}/items/reject", decided).then().statusCode(200)
            .body("items.find { it.operation == 'GET /pastry' }.decision", equalTo("rejected"));
      String undecided = generate();

      journal(undecided).body("entries", hasSize(0));
      given().accept(ContentType.JSON).when().get("/api/decisions").then().statusCode(200)
            .body("entries.proposalId", hasItem(decided)).body("entries.proposalId", not(hasItem(undecided)));
   }

   private static String generate() {
      return given()
            .accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");
   }

   private static ValidatableResponse journal(String proposalId) {
      return given().accept(ContentType.JSON).queryParam("proposal", proposalId).when().get("/api/decisions").then()
            .statusCode(200);
   }
}
