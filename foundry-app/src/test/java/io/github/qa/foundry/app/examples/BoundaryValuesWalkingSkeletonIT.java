package io.github.qa.foundry.app.examples;

import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.empty;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class BoundaryValuesWalkingSkeletonIT {

   // Walking skeleton of S1_Claire obtient chaque borne du prix et la valeur juste
   // à l'extérieur
   @Test
   void S1_walkingSkeleton_generatesBoundaryValuesOfThePriceCitingTheirAlgorithm() {
      FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.SHOP_CONTRACT), "boundary-values").then()
            .statusCode(201).contentType(ContentType.JSON).body("items", not(empty()))
            .body("items.algorithm", everyItem(equalTo("boundary.values v1")))
            .body("items.itemName", hasItem("boundary.values price 1000.00"));
   }
}
