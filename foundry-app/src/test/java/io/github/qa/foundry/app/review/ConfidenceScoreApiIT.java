package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.equalTo;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The confidence score of each item of a proposal (E4.3, E4.6) as the Review
 * screen and {@code foundry review list} read it:
 * {@code GET /api/proposals/{id}} gives each item its score, its share per
 * origin with the fixed weights {@code confidence.origins v1}, and whether it
 * is below the threshold of the caller's own team space:
 * {@code confidence-team} writes {@code confidenceThreshold: 0.96},
 * {@code payments-team} writes none and has 0.80. The boundary values of
 * {@code PATCH /pastry/{name}} of API Pastry 2.0 hold contract, dictionary and
 * technique values.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "confidence-team")
class ConfidenceScoreApiIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MAXIMUM_NAME = "boundary.values price 999.99";
   private static final String MINIMUM = "items.find { it.itemName == 'boundary.values price 0.01' }.confidence";
   private static final String MAXIMUM = "items.find { it.itemName == '" + MAXIMUM_NAME + "' }.confidence";

   // AC-01 — Score par artefact (FR-403)
   @Test
   void AC01_eachItemHasItsScoreFromTheOriginsOfItsValues() {
      review(generated()).body(MINIMUM + ".score", equalTo("0.96")).body(MAXIMUM + ".score", equalTo("0.94"))
            .body("weights", equalTo("confidence.origins v1"));
   }

   // AC-02 — Score expliqué par l'origine (FR-406): 2 technique values, 7
   // contract values and 2 dictionary values out of 11
   @Test
   void AC02_theDetailOfAScoreGivesTheContributionOfEachOrigin() {
      review(generated()).body(MINIMUM + ".shares.kind", contains("technique", "contract", "dictionary"))
            .body(MINIMUM + ".shares.values", contains(2, 7, 2))
            .body(MINIMUM + ".shares.weight", contains("1.00", "1.00", "0.80"))
            .body(MINIMUM + ".shares.contribution", contains("0.18", "0.64", "0.14"));
   }

   // AC-03 — Comparaison au seuil (FR-403): 0.94 (0.945 exactly, shown rounded
   // down) is below 0.96, 0.96 is not
   @Test
   void AC03_anItemBelowTheThresholdOfTheTeamSpaceIsMarked() {
      review(generated()).body("threshold", equalTo("0.96")).body("thresholdInvalid", equalTo(false))
            .body(MAXIMUM + ".belowThreshold", equalTo(true)).body(MINIMUM + ".belowThreshold", equalTo(false));
   }

   @Test
   @TestSecurity(user = "Claire", roles = "confidence-invalid-team")
   void aThresholdWrittenWithACommaIsHeldAsTheDefaultOneAndSaidInvalid() {
      review(generated()).body("threshold", equalTo("0.80")).body("thresholdInvalid", equalTo(true))
            .body(MAXIMUM + ".belowThreshold", equalTo(false));
   }

   @Test
   void anUnknownProposalIsNotFoundWhateverTheThreshold() {
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", "no-such-proposal").then().statusCode(404);
   }

   @Test
   @TestSecurity(user = "Claire", roles = "payments-team")
   void aTeamSpaceThatWritesNoThresholdHasTheDefaultOne() {
      review(generated()).body("threshold", equalTo("0.80")).body(MAXIMUM + ".belowThreshold", equalTo(false));
   }

   @Test
   void aCorrectedValueCountsAsWrittenByAPerson() {
      String proposal = generated();

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MAXIMUM_NAME, "path", "request.body.price", "value",
                  "999.98"))
            .when().post("/api/proposals/{id}/items/correct", proposal).then().statusCode(200)
            .body(MAXIMUM + ".shares.kind", contains("reviewer", "technique", "contract", "dictionary"))
            .body(MAXIMUM + ".shares.values", contains(1, 1, 6, 3));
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
