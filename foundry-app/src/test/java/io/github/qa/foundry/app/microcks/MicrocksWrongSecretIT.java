package io.github.qa.foundry.app.microcks;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Foundry configured with a wrong secret for its Microcks service account, its
 * secret a mounted file as the Helm chart does it: Keycloak refuses the token,
 * so the page is told « Microcks indisponible » (E1.1). Runs against the
 * Microcks protected by a real Keycloak ({@link KeycloakProtectedMicrocks}).
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksWrongSecretIT.WrongSecret.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class MicrocksWrongSecretIT {

   @Test
   void aWrongServiceAccountSecretIsReportedAsMicrocksUnavailable() {
      given().header("Accept-Language", "fr").get("/api/microcks/apis").then().statusCode(503)
            .body("reason", equalTo("MicrocksUnavailable")).body("message", equalTo("Microcks indisponible"));
   }

   /** Points Foundry at the protected Microcks with a wrong client secret file. */
   public static class WrongSecret implements QuarkusTestResourceLifecycleManager {
      @Override
      public Map<String, String> start() {
         try {
            Path secret = Files.createTempFile("microcks-client-secret", "");
            Files.writeString(secret, "not-the-secret");
            return Map.of("foundry.microcks.url", KeycloakProtectedMicrocks.microcks().toString(),
                  "foundry.microcks.token-url", KeycloakProtectedMicrocks.tokenEndpoint().toString(),
                  "foundry.microcks.client-id", KeycloakProtectedMicrocks.CLIENT, "foundry.microcks.client-secret-path",
                  secret.toString());
         } catch (IOException e) {
            throw new UncheckedIOException(e);
         }
      }

      @Override
      public void stop() {
         // The containers stay for the JVM; Testcontainers removes them at exit.
      }
   }
}
