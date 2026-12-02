package io.github.qa.foundry.app.languages;

import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.notNullValue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import org.junit.jupiter.api.Test;

/**
 * AC-02 (FR-121, NFR-008) through the HTTP resources: Karim, who reads Foundry
 * in English, works in payments-team, whose {@code .foundry/config.yaml} says
 * {@code prLanguage: fr} (story #32); he prepares a pull request description
 * and gets it in French. Team spaces are under src/test/resources/team-spaces/.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class PullRequestDescriptionIT {
   private final Foundry karim = Foundry.readIn("en");

   // Walking skeleton of S1_Karim prépare une description de PR dans la langue de
   // son équipe
   @Test
   void walkingSkeleton_karimGetsThePullRequestDescriptionInHisTeamsLanguage() {
      JsonPath review = karim.generatePastryExamples();

      karim.pullRequestDescription(review.getString("proposalId")).then().statusCode(200)
            .contentType("application/json").body("title", notNullValue()).body("body", notNullValue())
            .body("language", equalTo("fr"));
   }

   // S1_Karim prépare une description de PR dans la langue de son équipe — the
   // French text, the file path never translated
   @Test
   void S1_theDescriptionIsWrittenInFrenchAndCitesTheExamplesFileAsItIs() {
      JsonPath review = karim.generatePastryExamples();

      karim.pullRequestDescription(review.getString("proposalId")).then().statusCode(200)
            .body("title", equalTo("Exemples pour API Pastry 2.0"))
            // three nominal examples and, since story #10, the declared 404
            .body("body", containsString("4 exemples pour API Pastry 2.0"))
            .body("body", containsString("`examples/api-pastry-2.0.examples.yaml`"));
   }

   // Each team space its own language: claims-team says prLanguage: en
   @Test
   @TestSecurity(user = "karim", roles = "claims-team")
   void aTeamSpaceThatWritesInEnglishGetsTheDescriptionInEnglish() {
      JsonPath review = karim.generatePastryExamples();

      karim.pullRequestDescription(review.getString("proposalId")).then().statusCode(200)
            .body("language", equalTo("en")).body("title", equalTo("Examples for API Pastry 2.0"));
   }

   // An absent proposal is not found, in the person's language
   @Test
   void anAbsentProposalHasNoDescription() {
      karim.pullRequestDescription("no-such-proposal").then().statusCode(404)
            .body("reason", equalTo("ProposalNotFound")).body("message", equalTo("no such proposal"));
   }
}
