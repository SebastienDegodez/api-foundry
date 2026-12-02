package io.github.qa.foundry.app.examples;

import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.hasSize;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class DeclaredErrorsWalkingSkeletonIT {

   // Walking skeleton of S1_Claire obtient un exemple pour la réponse « non
   // trouvée » déclarée
   @Test
   void S1_walkingSkeleton_generatesADeclaredErrorExampleForTheNotFoundResponseOfApiPastry() {
      FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT)).then().statusCode(201)
            .contentType(ContentType.JSON)
            .body("items.findAll { it.operation == 'GET /pastry/{name}' && it.technique == 'declared-error' }",
                  hasSize(1))
            .body("items.technique", hasItem("declared-error"));
   }
}
