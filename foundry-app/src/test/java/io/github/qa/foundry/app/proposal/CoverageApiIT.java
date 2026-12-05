package io.github.qa.foundry.app.proposal;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * The coverage of a proposal stays in the team space that generated it (E5.2,
 * NFR-001): its team reads it, another team space is answered that the proposal
 * does not exist, as for any other read of a proposal.
 */
@QuarkusTest
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class CoverageApiIT {
   private String proposal;

   @Test
   @Order(1)
   @TestSecurity(user = "claire", roles = "payments-team")
   void theTeamThatGeneratedTheProposalReadsItsCoverage() {
      proposal = given()
            .accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");

      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/coverage", proposal).then().statusCode(200);
   }

   @Test
   @Order(2)
   @TestSecurity(user = "karim", roles = "claims-team")
   void anotherTeamSpaceIsAnsweredThatTheProposalDoesNotExist() {
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/coverage", proposal).then().statusCode(404)
            .body("reason", equalTo("ProposalNotFound"));
   }
}
