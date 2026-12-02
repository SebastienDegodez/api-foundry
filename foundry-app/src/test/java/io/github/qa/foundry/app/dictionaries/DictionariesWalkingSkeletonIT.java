package io.github.qa.foundry.app.dictionaries;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.oneOf;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.net.URISyntaxException;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * Claire's team space is payments-team: its .foundry/dictionaries/ under
 * src/test/resources/team-spaces/ holds pastry-names.csv (name: Millefeuille,
 * Eclair, Paris-Brest).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DictionariesWalkingSkeletonIT {
   private static final String PASTRY = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";
   // The pastry name a request sends: the name reading a pastry answers reuses
   // the one its path asks for, which the contract declares.
   private static final String NAME = "items.find { it.operation == 'PATCH /pastry/{name}' }.values.find { it.path == 'request.body.name' }";

   // Walking skeleton of S1_Claire obtient des noms de pâtisserie tirés de
   // pastry-names.csv, avec l'origine qui nomme le fichier
   @Test
   void S1_walkingSkeleton_theNameOfChangingAPastryComesFromPastryNamesCsv() {
      given().accept(ContentType.JSON).multiPart("contract", resource(PASTRY).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).contentType(ContentType.JSON)
            .body(NAME + ".value", oneOf("\"Millefeuille\"", "\"Eclair\"", "\"Paris-Brest\""))
            .body(NAME + ".origin", equalTo("dictionary pastry-names.csv"));
   }

   private static Path resource(String name) {
      try {
         return Path.of(DictionariesWalkingSkeletonIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
