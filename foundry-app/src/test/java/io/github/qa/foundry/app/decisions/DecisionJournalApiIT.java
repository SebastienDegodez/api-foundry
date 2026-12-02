package io.github.qa.foundry.app.decisions;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;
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
import io.restassured.response.Response;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;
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
   private static final String TEAM_SPACE = "Foundry-Team-Space";

   @Test
   void acceptationsOfAnApprovedProposalPointAtItsArchive() {
      String proposalId = generate();
      List<Map<String, String>> items = items(proposalId);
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

   @Test
   void aRejectedExampleIsNotInTheApprovedArchive() throws IOException {
      String proposalId = generate();
      List<Map<String, String>> items = items(proposalId);
      items.forEach(item -> decide(proposalId, "GET /pastry".equals(item.get("operation")) ? "reject" : "accept", item)
            .then().statusCode(200));
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposalId).then().statusCode(200);

      String delivered = examplesIn(given().when().get("/api/proposals/{id}/archive", proposalId).then().statusCode(200)
            .extract().asByteArray());

      assertFalse(delivered.contains("GET /pastry:"), delivered);
      assertTrue(delivered.contains("GET /pastry/{name}:"), delivered);
   }

   @Test
   void aDecisionOnAnApprovedProposalIsRefused() {
      String proposalId = generate();
      List<Map<String, String>> items = items(proposalId);
      items.forEach(item -> decide(proposalId, "accept", item).then().statusCode(200));
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposalId).then().statusCode(200);

      decide(proposalId, "reject", items.get(0)).then().statusCode(409).body("reason",
            equalTo("ProposalAlreadyApproved"));
   }

   @Test
   void aReviewerInTheBodyIsIgnored() {
      String proposalId = generate();

      decide(proposalId, "reject", Map.of("operation", "GET /pastry", "itemName", "nominal", "reviewer", "mallory"))
            .then().statusCode(200);

      journal(proposalId).body("entries.reviewer", equalTo(List.of("claire")));
   }

   @Test
   void aDecisionWithoutItsItemIsABadRequest() {
      String proposalId = generate();

      given().accept(ContentType.JSON).contentType(ContentType.JSON).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(400);
      decide(proposalId, "reject", Map.of("operation", "GET /pastry")).then().statusCode(400);
      journal(proposalId).body("entries", hasSize(0));
   }

   @Test
   @TestSecurity(user = "claire", roles = {"payments-team", "qa-team"})
   void aTeamSpaceNeverSeesAnotherTeamSpacesDecisions() {
      String proposalId = given()
            .header(TEAM_SPACE, "payments-team").accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");
      given().header(TEAM_SPACE, "payments-team").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "GET /pastry", "itemName", "nominal", "reason", "doublon")).when()
            .post("/api/proposals/{id}/items/reject", proposalId).then().statusCode(200);

      given().header(TEAM_SPACE, "qa-team").accept(ContentType.JSON).when().get("/api/decisions").then().statusCode(200)
            .body("entries.proposalId", not(hasItem(proposalId)));
      given().header(TEAM_SPACE, "qa-team").accept(ContentType.JSON).queryParam("proposal", proposalId).when()
            .get("/api/decisions").then().statusCode(200).body("entries", hasSize(0));
      given().header(TEAM_SPACE, "qa-team").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "GET /pastry", "itemName", "nominal", "reason", "doublon")).when()
            .post("/api/proposals/{id}/items/reject", proposalId).then().statusCode(404)
            .body("reason", equalTo("ProposalNotFound"));
   }

   @Test
   void aRejectionOfAnUnknownProposalIsNotFound() {
      decide("no-such-proposal", "reject", Map.of("operation", "GET /pastry", "itemName", "nominal")).then()
            .statusCode(404).body("reason", equalTo("ProposalNotFound"));
   }

   private static List<Map<String, String>> items(String proposalId) {
      return given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .extract().jsonPath().getList("items.collect { [operation: it.operation, itemName: it.itemName] }");
   }

   private static Response decide(String proposalId, String decision, Map<String, String> body) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON).body(body).when()
            .post("/api/proposals/{id}/items/" + decision, proposalId);
   }

   private static String examplesIn(byte[] archive) throws IOException {
      try (ZipInputStream zip = new ZipInputStream(new ByteArrayInputStream(archive))) {
         StringBuilder content = new StringBuilder();
         for (ZipEntry entry = zip.getNextEntry(); entry != null; entry = zip.getNextEntry()) {
            content.append(new String(zip.readAllBytes(), StandardCharsets.UTF_8));
         }
         return content.toString();
      }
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
