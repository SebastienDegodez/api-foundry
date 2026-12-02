package io.github.qa.foundry.app.examples;

import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasSize;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class GenerateExamplesWalkingSkeletonIT {

   // Walking skeleton of S1_Karim obtient un exemple nominal pour chaque opération
   // du contrat
   @Test
   void S1_walkingSkeleton_generatesOneNominalExamplePerOperationOfApiPastry() {
      FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT)).then().statusCode(201)
            .contentType(ContentType.JSON).body("items.findAll { it.technique == 'nominal' }", hasSize(3))
            .body("items.findAll { it.technique == 'nominal' }.itemName", everyItem(equalTo("nominal")));
   }
}
