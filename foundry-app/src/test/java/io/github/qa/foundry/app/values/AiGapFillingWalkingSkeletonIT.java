package io.github.qa.foundry.app.values;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of the AI gap filling (E4.4, E4.5) through the real entry
 * point: the team space {@code ai-team} allows Copilot CLI in its
 * {@code config.yaml}, the instance enables it with a scripted executable in
 * its place ({@code src/test/resources/ai/copilot}, no network), and the
 * generation of API Pastry 2.0 fills the price no deterministic source gives.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "ai-team")
class AiGapFillingWalkingSkeletonIT {
   private static final String PASTRY = "reference/api-pastry-2.0-ai/api-pastry-2.0.yaml";
   private static final String PRICE = "items.find { it.operation == 'POST /pastry' }.values.find { it.path == 'request.body.price' }";

   // Walking skeleton of S1_Karim obtient de l'IA le prix qu'aucune source
   // déterministe ne fournit, avec le fournisseur et le modèle
   @Test
   void S1_walkingSkeleton_theAiFillsThePriceWithItsProviderAndModel() {
      given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(PASTRY).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).contentType(ContentType.JSON)
            .body(PRICE + ".value", equalTo("12.50")).body(PRICE + ".origin", equalTo("ai copilot-cli gpt-4.1"))
            .body("files.path", hasItem("examples/api-pastry-2.0.ai-examples.yaml"));
   }
}
