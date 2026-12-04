package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.notNullValue;
import static org.hamcrest.Matchers.nullValue;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.ValidatableResponse;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Automatic acceptance through HTTP (E4.3, E1.13, §11 Audit): {@code
 * auto-accept-team} writes {@code confidenceThreshold: 0.90} and
 * {@code autoAccept: true}, so the boundary values of API Pastry 2.0 it
 * generates at or above 0.90 come back accepted by the team rule, journaled in
 * its name; {@code payments-team} writes no rule and has none. Neither an AI
 * value ({@code auto-accept-ai-team}, threshold 0.00) nor a secret in what
 * would leave is ever accepted by the rule. A member cancels an automatic
 * acceptance: back to pending before approval, a withdrawal proposal after it,
 * whose pull request a person opens. Nothing is written to any repository by
 * the rule or the cancellation.
 */
@QuarkusTest
@TestSecurity(user = "Karim", roles = "auto-accept-team")
class AutomaticAcceptanceApiIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";
   private static final String AI_CONTRACT = "reference/api-pastry-2.0-ai/api-pastry-2.0.yaml";
   private static final String SECRET_CONTRACT = "reference/api-pastry-2.0-secret/api-pastry-2.0.yaml";
   private static final String AI_PRICE = "items.find { it.operation == 'POST /pastry' }.values.find { it.path == 'request.body.price' }";
   private static final String AUTOMATIC = "items.findAll { it.decision == 'automatically_accepted' }";

   // AC-01 — Fusion automatique autorisée (FR-403, NFR-006)
   @Test
   void AC01_theItemsAtOrAboveTheThresholdAreAcceptedByTheTeamRuleAndJournaledInItsName() {
      String proposal = generated();

      review(proposal).body("automaticAcceptance", equalTo(true)).body("threshold", equalTo("0.90"))
            .body(AUTOMATIC + ".itemName", hasItem(MINIMUM))
            .body(AUTOMATIC + ".confidence.score", everyItem(not(nullValue())));
      JsonPath review = review(proposal).extract().jsonPath();
      List<String> scores = review.getList(AUTOMATIC + ".confidence.score");
      assertTrue(scores.stream().allMatch(score -> Double.parseDouble(score) >= 0.90), scores::toString);
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("automaticAcceptance", equalTo(true))
            .body("entries.findAll { it.decision == 'automatically_accepted' }.reviewer",
                  everyItem(equalTo("team rule")))
            .body("entries.find { it.itemName == '" + MINIMUM + "' }.reason", equalTo("0.96 ≥ 0.90"));
   }

   // AC-02 — Jamais sans autorisation (FR-403)
   @Test
   @TestSecurity(user = "Claire", roles = "payments-team")
   void AC02_aTeamWithoutTheRuleHasNoAutomaticAcceptance() {
      String proposal = generated();

      review(proposal).body("automaticAcceptance", equalTo(false)).body(AUTOMATIC, empty());
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("automaticAcceptance", equalTo(false)).body("entries", empty());
      cancel(proposal, MINIMUM).statusCode(409);
   }

   // AC-03 — Annulation avant l'approbation : l'exemple attend une personne
   @Test
   void AC03_aCancellationBeforeApprovalPutsTheItemBackToPendingAndIsJournaled() {
      String proposal = generated();

      cancel(proposal, MINIMUM).statusCode(200).body("withdrawalProposalId", nullValue())
            .body("proposal.items.find { it.itemName == '" + MINIMUM + "' }.decision", equalTo("pending"));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries[0].decision", equalTo("acceptance_cancelled")).body("entries[0].reviewer", equalTo("Karim"));
      cancel(proposal, MINIMUM).statusCode(409);
   }

   // AC-03 — Annulation après l'approbation : une PR de retrait est proposée
   @Test
   void AC03_aCancellationAfterApprovalProposesAWithdrawalWithoutTheExample() {
      String proposal = generated();
      JsonPath review = review(proposal).extract().jsonPath();
      for (Map<String, Object> item : review
            .<Map<String, Object>>getList("items.findAll { it.decision == 'pending' }")) {
         given().accept(ContentType.JSON).contentType(ContentType.JSON)
               .body(Map.of("operation", item.get("operation"), "itemName", item.get("itemName"))).when()
               .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);
      }
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposal).then().statusCode(200);

      String withdrawal = cancel(proposal, MINIMUM).statusCode(200).body("withdrawalProposalId", notNullValue())
            .body("proposal.approved", equalTo(true))
            .body("proposal.items.find { it.itemName == '" + MINIMUM + "' }.decision", equalTo("withdrawn")).extract()
            .path("withdrawalProposalId");

      JsonPath withdrawn = review(withdrawal).body("items", empty()).body("pendingCount", equalTo(0))
            .body("notes[0].reason", equalTo("AutomaticAcceptanceWithdrawn"))
            .body("notes[0].parameters", equalTo(List.of(OPERATION, MINIMUM, proposal))).extract().jsonPath();
      assertFalse(withdrawn.getString("files[0].content").contains(MINIMUM), withdrawn.getString("files[0].content"));
      assertTrue(review(proposal).extract().jsonPath().getString("files[0].content").contains(MINIMUM));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries[0].decision", equalTo("acceptance_cancelled"))
            .body("entries[0].reason", equalTo(withdrawal));
      cancel(proposal, MINIMUM).statusCode(409);
   }

   // AC-02 — Une valeur IA laisse l'exemple à une personne, même au seuil 0.00
   @Test
   @TestSecurity(user = "Karim", roles = "auto-accept-ai-team")
   void AC02_anAiValueLeavesItsExampleToAPersonEvenAtThresholdZero() {
      String proposal = given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(AI_CONTRACT).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).body(AI_PRICE + ".origin", equalTo("ai copilot-cli gpt-4.1"))
            .extract().path("proposalId");

      review(proposal).body("automaticAcceptance", equalTo(true))
            .body("items.find { it.operation == 'POST /pastry' }.decision", equalTo("pending"));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries.findAll { it.operation == 'POST /pastry' }", empty());
   }

   // AC-02 — Un secret dans ce qui partirait laisse tout à une personne
   @Test
   void AC02_aSecretInWhatWouldLeaveLeavesEveryExampleToAPerson() {
      String proposal = given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(SECRET_CONTRACT).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).extract().path("proposalId");

      JsonPath review = review(proposal).body("automaticAcceptance", equalTo(true)).body(AUTOMATIC, empty()).extract()
            .jsonPath();
      assertTrue(review.getString("files.content").contains("AKIA2E0A8F3B244C9986"), review.getString("files.path"));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries", empty());
   }

   private static ValidatableResponse cancel(String proposal, String item) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", item)).when()
            .post("/api/proposals/{id}/items/cancel-acceptance", proposal).then();
   }

   private static String generated() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }

   private static ValidatableResponse review(String proposal) {
      return given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposal).then().statusCode(200);
   }
}
