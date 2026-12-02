package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import java.math.BigDecimal;
import java.util.HashMap;
import java.util.List;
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
   private static final String TEAM_SPACE = "Foundry-Team-Space";
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";

   @Test
   void aCorrectionChangesTheValueInTheExampleAndInTheItemWhichAwaitsADecisionAgain() throws JsonProcessingException {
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
            .body("files[0].content", containsString("price: 0.10"));
      JsonNode example = example(proposal);
      assertEquals(0, new BigDecimal("0.10").compareTo(example.at("/request/body/price").decimalValue()),
            "the corrected value: " + example);
      assertEquals(0, new BigDecimal("0.01").compareTo(example.at("/response/body/price").decimalValue()),
            "a value the correction does not name stays as generated: " + example);

      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries[0].decision", equalTo("corrected"))
            .body("entries[0].reason", equalTo("request.body.price: 0.01 → 0.10"))
            .body("entries[0].reviewer", equalTo("Claire"));
   }

   @Test
   void aValueTheExampleDoesNotCarryIsRefusedAndNothingIsJournaled() {
      String proposal = generated();

      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.flavour", "value", "\"vanilla\""))
            .statusCode(422).body("reason", equalTo("CorrectedValueNotTraced"))
            .body("message", containsString("request.body.flavour"));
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
   void aValueThatIsNotWhollyJsonIsKeptAsTheTextThePersonWrote() throws JsonProcessingException {
      String proposal = generated();

      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.description", "value",
                  "12 monkeys"))
            .statusCode(200).body("items.find { it.itemName == '" + MINIMUM
                  + "' }.values.find { it.path == 'request.body.description' }.value", equalTo("12 monkeys"));

      assertEquals("12 monkeys", example(proposal).at("/request/body/description").asText());
   }

   @Test
   void aBlankValueOrABodyWithoutItsItemIsABadRequestAndNothingIsJournaled() {
      String proposal = generated();

      correct(proposal, Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price", "value", ""))
            .statusCode(400);
      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price", "value", "   "))
            .statusCode(400);
      correct(proposal, Map.of("itemName", MINIMUM, "path", "request.body.price", "value", "0.10")).statusCode(400);
      correct(proposal, Map.of("operation", OPERATION, "path", "request.body.price", "value", "0.10")).statusCode(400);
      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries.size()", equalTo(0));
   }

   @Test
   void anItemTheProposalDoesNotHoldIsNotFound() {
      correct(generated(),
            Map.of("operation", OPERATION, "itemName", "no such item", "path", "request.body.price", "value", "0.10"))
            .statusCode(404).body("reason", equalTo("ReviewItemNotFound"));
   }

   @Test
   @TestSecurity(user = "Claire", roles = {"payments-team", "qa-team"})
   void aProposalOfAnotherTeamSpaceIsNotFound() {
      String proposal = given().header(TEAM_SPACE, "payments-team").accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");

      given().header(TEAM_SPACE, "qa-team").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price", "value", "0.10"))
            .when().post("/api/proposals/{id}/items/correct", proposal).then().statusCode(404)
            .body("reason", equalTo("ProposalNotFound"));
   }

   @Test
   void aCorrectionAfterTheApprovalIsAConflictAndNothingChanges() {
      String proposal = generated();
      List<Map<String, String>> items = given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposal)
            .then().statusCode(200).extract().jsonPath()
            .getList("items.collect { [operation: it.operation, itemName: it.itemName] }");
      items.forEach(item -> given().accept(ContentType.JSON).contentType(ContentType.JSON).body(item).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200));
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposal).then().statusCode(200);

      correct(proposal,
            Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.price", "value", "0.10"))
            .statusCode(409).body("reason", equalTo("ProposalAlreadyApproved"));
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposal).then().statusCode(200)
            .body("files[0].content", not(containsString("price: 0.10")));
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

   @Test
   void theDescriptionKeepsAnUnderscoreInsideAWordAsWritten() {
      String proposal = given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "equivalence-partitions").when().post("/api/proposals").then().statusCode(201)
            .extract().path("proposalId");

      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/pull-request-description", proposal).then()
            .statusCode(200).body("body", containsString("SOLD_OUT")).body("body", not(containsString("SOLD\\_OUT")));
   }

   /** The example of the corrected item, as its APIExamples file holds it. */
   private static JsonNode example(String proposal) throws JsonProcessingException {
      String file = given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposal).then().statusCode(200)
            .extract().path("files[0].content");
      return new ObjectMapper(new YAMLFactory()).readTree(file).path("operations").path(OPERATION).path(MINIMUM);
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
