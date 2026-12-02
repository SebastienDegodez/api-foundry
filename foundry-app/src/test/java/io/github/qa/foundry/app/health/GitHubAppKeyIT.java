package io.github.qa.foundry.app.health;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.containsString;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.QuarkusTestProfile;
import io.quarkus.test.junit.TestProfile;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * AC-02 (NFR-005): Foundry starts with the GitHub App key the chart mounts from
 * the existing Secret foundry-github-app (key private-key.pem), and never shows
 * its value.
 */
@QuarkusTest
@TestProfile(GitHubAppKeyIT.KeyMounted.class)
class GitHubAppKeyIT {
   static final String KEY_FILE = "src/test/resources/github-app/private-key.pem";
   static final String KEY_MARKER = "test-only-github-app-key-7f3c";

   public static class KeyMounted implements QuarkusTestProfile {
      @Override
      public Map<String, String> getConfigOverrides() {
         return Map.of("foundry.github-app.private-key-path", KEY_FILE);
      }
   }

   // S2_Nadia référence le Secret existant foundry-github-app et Foundry démarre
   // avec la clé
   @Test
   void S2_foundryIsReadyWithTheMountedKeyAndNeverShowsIt() {
      given().get("/q/health/ready").then().statusCode(200).body("status", equalTo("UP"))
            .body("checks.find { it.name == 'github-app-key' }.status", equalTo("UP"))
            .body("checks.find { it.name == 'github-app-key' }.data.path", equalTo(KEY_FILE))
            .body(not(containsString(KEY_MARKER)));
   }
}
