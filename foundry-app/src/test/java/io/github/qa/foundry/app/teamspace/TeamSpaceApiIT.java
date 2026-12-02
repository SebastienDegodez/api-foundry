package io.github.qa.foundry.app.teamspace;

import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import java.nio.charset.StandardCharsets;
import org.junit.jupiter.api.Test;

/**
 * The rules of story #32 that need the real adapters (team folder on disk, YAML
 * writer, message files) and the entry point's identity, proven through the
 * HTTP resources of foundry-app. The caller belongs to payments-team and
 * claims-team; their folders are under src/test/resources/team-spaces/.
 */
@QuarkusTest
@TestSecurity(user = "nadia", roles = {"payments-team", "claims-team", "seedless-team"})
class TeamSpaceApiIT {

   // S1_Un membre de claims-team ne voit pas le dictionnaire de payments-team —
   // the proposals of a team space are not found from another one
   @Test
   void S1_aProposalOfPaymentsTeamIsNotFoundFromClaimsTeam() {
      String proposalId = TeamSpaceApi.generateExamples("payments-team").then().statusCode(201).extract()
            .path("proposalId");

      TeamSpaceApi.retrieveProposal("payments-team", proposalId).then().statusCode(200);
      TeamSpaceApi.retrieveProposal("claims-team", proposalId).then().statusCode(404).body("reason",
            equalTo("ProposalNotFound"));
   }

   // S2_Karim obtient des fichiers identiques en générant deux fois avec la graine
   // 4211 — the real APIExamples files, byte for byte
   @Test
   void S2_twoGenerationsWithTheSeed4211GiveIdenticalFiles() {
      JsonPath first = TeamSpaceApi.generateExamples("payments-team").then().statusCode(201).extract().jsonPath();
      JsonPath second = TeamSpaceApi.generateExamples("payments-team").then().statusCode(201).extract().jsonPath();

      String firstFile = first.getString("files[0].content");
      assertFalse(firstFile == null || firstFile.isEmpty(), "la génération écrit un fichier APIExamples");
      assertArrayEquals(firstFile.getBytes(StandardCharsets.UTF_8),
            second.getString("files[0].content").getBytes(StandardCharsets.UTF_8));
   }

   // S2 — the seed and the PR language come from .foundry/config.yaml
   @Test
   void S2_theTeamSettingsShowTheSeedAndPrLanguageOfTheConfiguration() {
      TeamSpaceApi.settings("payments-team").then().statusCode(200).body("teamSpace", equalTo("payments-team"))
            .body("seed", equalTo("4211")).body("prLanguage", equalTo("fr"));
   }

   // S3_Karim est refusé quand il génère sans graine dans la configuration
   @Test
   void S3_generationWithoutSeedIsRefusedNamingTheFileAndTheKey() {
      TeamSpaceApi.generateExamples("seedless-team").then().statusCode(422).body("reason", equalTo("SeedMissing"))
            .body("message", equalTo("graine manquante dans .foundry/config.yaml (clé « seed »)"));
   }

   // Access control: a team space the caller does not belong to
   @Test
   void aTeamSpaceTheCallerDoesNotBelongToIsForbidden() {
      TeamSpaceApi.dictionaries("orders-team").then().statusCode(403).body("reason", equalTo("NotATeamSpaceMember"));
   }

   // Access control: a caller of several team spaces names the one they work in
   @Test
   void aCallerOfSeveralTeamSpacesMustChooseOne() {
      TeamSpaceApi.dictionariesWithoutTeamSpace().then().statusCode(400).body("reason", equalTo("TeamSpaceNotChosen"));
   }
}
