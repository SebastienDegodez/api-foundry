package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import java.util.HashMap;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The HTTP resource of a correction (E5.1), the one the Review screen and
 * {@code foundry review correct} call:
 * {@code POST /api/proposals/{id}/items/correct} with the item's
 * {@code operation} and {@code itemName}, the {@code path} of the value and its
 * new {@code value} as JSON text; 200 with the proposal review, the item
 * pending again and its value from the {@code reviewer}; the correction
 * journaled. And the refusals the review meets.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
class ReviewDecisionsApiIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";

   @Test
   void aCorrectionChangesTheValueInTheExampleAndInTheItemWhichAwaitsADecisionAgain() {
      String proposal = generated();
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM)).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);

      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price", "value", "0.10"))
            .statusCode(200).body("items.find { it.itemName == '" + MINIMUM + "' }.decision", equalTo("pending"))
            .body("items.find { it.itemName == '" + MINIMUM
                  + "' }.values.find { it.path == 'request.body.price' }.value", equalTo("0.10"))
            .body("items.find { it.itemName == '" + MINIMUM
                  + "' }.values.find { it.path == 'request.body.price' }.kind", equalTo("reviewer"))
            .body("files[0].content", containsString("price: 0.10"))
            .body("files[0].content", not(containsString("price: 0.01\n")));

      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries[0].decision", equalTo("corrected"))
            .body("entries[0].reason", equalTo("request.body.price: 0.01 → 0.10"))
            .body("entries[0].reviewer", equalTo("Claire"));
   }

   @Test
   void aValueTheExampleDoesNotCarryIsRefusedAndNothingIsJournaled() {
      String proposal = generated();

      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "response.body.size", "value", "\"XL\""))
            .statusCode(422).body("reason", equalTo("CorrectedValueNotTraced"))
            .body("message", containsString("response.body.size"));
      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries.size()", equalTo(0));
   }

   @Test
   void aCorrectionWithoutItsPathOrItsValueIsABadRequest() {
      String proposal = generated();
      Map<String, String> withoutValue = new HashMap<>(
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price"));

      correct(proposal, Map.of("operation", OPERATION, "itemName", MINIMUM, "value", "0.10")).statusCode(400);
      correct(proposal, withoutValue).statusCode(400);
   }

   @Test
   void generatingWithoutAContractFileIsABadRequest() {
      given().accept(ContentType.JSON).multiPart("technique", "nominal").when().post("/api/proposals").then()
            .statusCode(400);
   }

   @Test
   void theReviewNamesItsApiAndTheKindOfOriginOfEachValue() {
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", generated()).then().statusCode(200)
            .body("apiName", equalTo("API Pastry")).body("apiVersion", equalTo("2.0"))
            .body("items.find { it.itemName == '" + MINIMUM + "' }.values.kind", hasItem("technique"));
   }

   private static String generated() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }

   private static ValidatableResponse correct(String proposal, Map<String, String> body) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON).body(body).when()
            .post("/api/proposals/{id}/items/correct", proposal).then();
   }
}
