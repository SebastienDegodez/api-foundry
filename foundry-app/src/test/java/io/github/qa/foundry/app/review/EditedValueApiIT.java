package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/**
 * The HTTP resource the example editor of the Review screen asks at each
 * keystroke (E5.5): {@code POST /api/proposals/{id}/items/validation} with the
 * item, the path and the value typed so far answers whether the value conforms
 * to the schema of the contract (API Pastry 2.0: {@code size} in S, M, L,
 * {@code name} required, {@code price} from 0.01) and why not, in the person's
 * language; a correction the contract refuses is refused too.
 */
@QuarkusTest
@TestSecurity(user = "Claire", roles = "payments-team")
class EditedValueApiIT {
   private static final String OPERATION = "PATCH /pastry/{name}";
   private static final String MINIMUM = "boundary.values price 0.01";

   // AC-01 — Valeur valide (FR-505): price passé de 0.01 à 0.10 → validation verte
   @Test
   void AC01_aPriceOfZeroPointTenConformsToTheContract() {
      validate(generated(), "request.body.price", "0.10", "en").statusCode(200).body("conforms", equalTo(true))
            .body("findings", empty());
   }

   // AC-02 — Valeur hors contrat (FR-505): size passé à XL → « hors de l'enum S,
   // M, L »
   @Test
   void AC02_aSizeOfXlIsOutsideTheEnumAndItsCorrectionIsRefused() {
      String proposal = generated();

      validate(proposal, "request.body.size", "XL", "fr").statusCode(200).body("conforms", equalTo(false))
            .body("findings[0].reason", equalTo("OutOfEnum")).body("findings[0].detail", equalTo("S, M, L"))
            .body("findings[0].message", equalTo("hors de l'enum S, M, L"));
      validate(proposal, "request.body.size", "XL", "en").statusCode(200).body("findings[0].message",
            equalTo("outside the enum S, M, L"));

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM, "path", "request.body.size", "value", "XL"))
            .when().post("/api/proposals/{id}/items/correct", proposal).then().statusCode(422)
            .body("reason", equalTo("CorrectedValueOutOfContract")).body("message", containsString("request.body.size"))
            .body("message", containsString("outside the enum S, M, L"));
      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries.size()", equalTo(0));
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposal).then().statusCode(200)
            .body("files[0].content", not(containsString("XL")));
   }

   // AC-03 — Champ obligatoire vidé (FR-505): name vidé → « champ obligatoire »;
   // likewise a price that is not a number or is below the minimum, with its
   // detail
   @ParameterizedTest
   @CsvSource({"request.body.name, '', fr, RequiredField, message, champ obligatoire",
         "request.body.price, cheap, en, WrongType, detail, number",
         "request.body.price, 0.001, en, BelowMinimum, detail, 0.01"})
   void AC03_anEmptiedNameOrAPriceOutsideItsTypeOrMinimumIsRefusedWithItsReason(String path, String value,
         String language, String reason, String finding, String expected) {
      validate(generated(), path, value, language).statusCode(200).body("conforms", equalTo(false))
            .body("findings[0].reason", equalTo(reason)).body("findings[0]." + finding, equalTo(expected));
   }

   @Test
   void aValidationWithoutItsPathIsABadRequestAndAnAbsentProposalIsNotFound() {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM, "value", "XL")).when()
            .post("/api/proposals/{id}/items/validation", generated()).then().statusCode(400);
      validate("no-such-proposal", "request.body.size", "XL", "en").statusCode(404).body("reason",
            equalTo("ProposalNotFound"));
   }

   private static ValidatableResponse validate(String proposal, String path, String value, String language) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON).header("Accept-Language", language)
            .body(Map.of("operation", OPERATION, "itemName", MINIMUM, "path", path, "value", value)).when()
            .post("/api/proposals/{id}/items/validation", proposal).then();
   }

   private static String generated() {
      return given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(ReviewScreenJourneyIT.CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "boundary-values").when().post("/api/proposals").then().statusCode(201).extract()
            .path("proposalId");
   }
}
