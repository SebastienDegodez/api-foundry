package io.github.qa.foundry.app.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.infrastructure.microcks.MicrocksRestContracts;
import io.github.qa.foundry.infrastructure.microcks.MicrocksServiceAccount;
import java.time.Duration;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * Foundry's read-only service account against a Microcks protected by a real
 * Keycloak ({@link KeycloakProtectedMicrocks}, E1.1, §11 Tests): the connector
 * takes a client-credentials token at the configured token endpoint, sends it
 * as a bearer to Microcks, which refuses any read without one, keeps it while
 * it is valid and takes a new one once it has expired. A wrong secret leaves
 * Microcks unavailable. Needs Docker (Testcontainers).
 */
class MicrocksServiceAccountIT {
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final String ISSUED = "CLIENT_LOGIN";
   private static final String REFUSED = "CLIENT_LOGIN_ERROR";

   @Test
   void theTokenIsTakenSentAsABearerAndRenewedOnceExpired() throws InterruptedException {
      MicrocksRestContracts connector = connector(KeycloakProtectedMicrocks.SECRET);
      assertEquals(401, KeycloakProtectedMicrocks.anonymousStatus("/api/services?page=0&size=1"),
            "Microcks refuses a read without a token");
      int issuedBefore = KeycloakProtectedMicrocks.events(ISSUED);

      connector.importedApis();
      connector.importedApis();
      assertEquals(issuedBefore + 1, KeycloakProtectedMicrocks.events(ISSUED),
            "one token taken, sent as a bearer and kept while valid");

      Thread.sleep(KeycloakProtectedMicrocks.TOKEN_LIFESPAN.plusSeconds(1).toMillis());
      connector.importedApis();
      assertEquals(issuedBefore + 2, KeycloakProtectedMicrocks.events(ISSUED),
            "a new token once the first one has expired");
   }

   @Test
   void aWrongSecretLeavesMicrocksUnavailable() {
      int refusedBefore = KeycloakProtectedMicrocks.events(REFUSED);

      assertThrows(MicrocksUnavailable.class, connector("not-the-secret")::importedApis);
      assertEquals(refusedBefore + 1, KeycloakProtectedMicrocks.events(REFUSED), "Keycloak refused the secret");
   }

   private static MicrocksRestContracts connector(String secret) {
      return new MicrocksRestContracts(KeycloakProtectedMicrocks.microcks(), TIMEOUT, new MicrocksServiceAccount(
            Optional.of(KeycloakProtectedMicrocks.tokenEndpoint()), KeycloakProtectedMicrocks.CLIENT, secret));
   }
}
