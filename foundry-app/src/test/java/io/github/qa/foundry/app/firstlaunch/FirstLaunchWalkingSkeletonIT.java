package io.github.qa.foundry.app.firstlaunch;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.TestProfile;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

@QuarkusTest
@TestProfile(FirstLaunchProfile.class)
@TestSecurity(user = "nadia", roles = "payments-team")
class FirstLaunchWalkingSkeletonIT {

   @BeforeEach
   void noTeamFolder() {
      TeamSpacesDirectory.empty();
   }

   // Walking skeleton of S1_Nadia renseigne espace, contrats et livraison et
   // l'espace payments-team est opérationnel
   @Test
   void S1_walkingSkeleton_nadiaSetsUpPaymentsTeamAndTheSpaceIsOperational() {
      given().get("/api/team-space/setup").then().statusCode(200).contentType(ContentType.JSON)
            .body("teamSpace", equalTo("payments-team")).body("firstLaunch", equalTo(true));

      given().contentType(ContentType.JSON).body("""
            {"repository": "payments/order-api", "contractFiles": "**/openapi.{yaml,json}",
             "delivery": "pull-requests"}""").put("/api/team-space/setup").then().statusCode(200)
            .contentType(ContentType.JSON).body("firstLaunch", equalTo(false));

      given().get("/api/team-space/setup").then().statusCode(200).body("firstLaunch", equalTo(false))
            .body("repository", equalTo("payments/order-api")).body("delivery", equalTo("pull-requests"));
   }
}
