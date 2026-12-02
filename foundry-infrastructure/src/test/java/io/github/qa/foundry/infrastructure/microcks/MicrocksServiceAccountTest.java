package io.github.qa.foundry.infrastructure.microcks;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.net.URI;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The client secret of the service account only goes to a token endpoint over
 * HTTPS; plain HTTP is accepted on the loopback interface only.
 */
class MicrocksServiceAccountTest {
   private static final String SECRET = "foundry-reader-secret";

   @Test
   void aSecretIsRefusedForAPlainHttpTokenEndpoint() {
      Optional<URI> plain = Optional
            .of(URI.create("http://sso.example.com/realms/microcks/protocol/openid-connect/token"));

      assertThrows(IllegalArgumentException.class, () -> new MicrocksServiceAccount(plain, "foundry-reader", SECRET));
   }

   @Test
   void itsTextNeverShowsTheSecret() {
      MicrocksServiceAccount account = new MicrocksServiceAccount(
            Optional.of(URI.create("https://sso.example.com/realms/microcks/protocol/openid-connect/token")),
            "foundry-reader", SECRET);

      assertFalse(account.toString().contains(SECRET), account.toString());
      assertTrue(account.toString().contains("foundry-reader"), account.toString());
   }

   @ParameterizedTest
   @ValueSource(strings = {"https://sso.example.com/realms/microcks/protocol/openid-connect/token",
         "http://localhost:8180/realms/microcks/protocol/openid-connect/token",
         "http://127.0.0.1:8180/realms/microcks/protocol/openid-connect/token"})
   void aSecretGoesOverHttpsOrToTheLoopbackInterface(String endpoint) {
      assertDoesNotThrow(() -> new MicrocksServiceAccount(Optional.of(URI.create(endpoint)), "foundry-reader", SECRET));
   }
}
