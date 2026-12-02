package io.github.qa.foundry.app.health;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.QuarkusTestProfile;
import io.quarkus.test.junit.TestProfile;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * AC-02 (NFR-005), edge: a key path that names no readable file keeps the pod
 * out of the Service, yet alive, so the misconfigured Secret is visible.
 */
@QuarkusTest
@TestProfile(GitHubAppKeyMissingIT.KeyNotMounted.class)
class GitHubAppKeyMissingIT {
   static final String MISSING_KEY_FILE = "target/no-such-secret/private-key.pem";

   public static class KeyNotMounted implements QuarkusTestProfile {
      @Override
      public Map<String, String> getConfigOverrides() {
         return Map.of("foundry.github-app.private-key-path", MISSING_KEY_FILE);
      }
   }

   // S2_Nadia référence le Secret existant foundry-github-app et Foundry démarre
   // avec la clé — edge: key not mounted
   @Test
   void S2_foundryIsLiveButNotReadyWhenTheKeyFileIsMissing() {
      given().get("/q/health/live").then().statusCode(200).body("status", equalTo("UP"));
      given().get("/q/health/ready").then().statusCode(503).body("status", equalTo("DOWN"))
            .body("checks.find { it.name == 'github-app-key' }.status", equalTo("DOWN"))
            .body("checks.find { it.name == 'github-app-key' }.data.path", equalTo(MISSING_KEY_FILE));
   }
}
