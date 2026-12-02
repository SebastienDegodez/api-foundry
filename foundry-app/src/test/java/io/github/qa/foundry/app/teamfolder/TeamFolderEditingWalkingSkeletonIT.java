package io.github.qa.foundry.app.teamfolder;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The preview of a dictionary edit through the real chain: the HTTP resource of
 * foundry-app, the use cases, Team context reading the team folder on disk
 * ({@code src/test/resources/team-spaces/payments-qa-team}), wired by the
 * production composition root.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-qa-team")
class TeamFolderEditingWalkingSkeletonIT {

   // Walking skeleton of S1_Claire ajoute Paris-Brest à pastry-names.csv et la
   // prévisualisation de PR ne modifie que cette ligne
   @Test
   void claireAddsParisBrestToPastryNamesAndThePreviewAddsThatLine() {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("text", "name\nMillefeuille\nEclair\nReligieuse\nParis-Brest\n")).when()
            .post("/api/team-folder/dictionaries/pastry-names.csv/preview").then().statusCode(200)
            .body("path", equalTo(".foundry/dictionaries/pastry-names.csv")).body("addedLines", equalTo(1))
            .body("diff", hasItem(Map.of("kind", "ADDED", "text", "Paris-Brest")));
   }
}
