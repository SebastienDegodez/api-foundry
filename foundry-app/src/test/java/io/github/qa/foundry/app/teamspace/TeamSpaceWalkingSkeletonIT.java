package io.github.qa.foundry.app.teamspace;

import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestSecurity(user = "nadia", roles = {"payments-team", "claims-team"})
class TeamSpaceWalkingSkeletonIT {

   // Walking skeleton of S1_Un membre de claims-team ne voit pas le dictionnaire
   // de payments-team
   @Test
   void S1_walkingSkeleton_claimsTeamDoesNotListTheDictionaryOfPaymentsTeam() {
      TeamSpaceApi.dictionaries("payments-team").then().statusCode(200).contentType(ContentType.JSON).body("names",
            hasItem("iban-fr.csv"));
      TeamSpaceApi.dictionaries("claims-team").then().statusCode(200).contentType(ContentType.JSON).body("names",
            not(hasItem("iban-fr.csv")));
   }
}
