package io.github.qa.foundry.app.values;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import java.net.URISyntaxException;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class ValueResolutionWalkingSkeletonIT {
   private static final String PASTRY = "reference/api-pastry-2.0-values/api-pastry-2.0.yaml";

   // Walking skeleton of S1_Karim obtient le prix déclaré par le contrat plutôt
   // qu'un prix généré, avec l'origine « contrat »
   @Test
   void S1_walkingSkeleton_thePriceOfReadingAPastryIsTheContractsWithItsOrigin() {
      given().accept(ContentType.JSON).multiPart("contract", resource(PASTRY).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).contentType(ContentType.JSON)
            .body("items.find { it.operation == 'GET /pastry/{name}' }.values.find { it.path == 'response.body.price' }.value",
                  equalTo("4.4"))
            .body("items.find { it.operation == 'GET /pastry/{name}' }.values.find { it.path == 'response.body.price' }.origin",
                  equalTo("contract"));
   }

   private static Path resource(String name) {
      try {
         return Path.of(ValueResolutionWalkingSkeletonIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
