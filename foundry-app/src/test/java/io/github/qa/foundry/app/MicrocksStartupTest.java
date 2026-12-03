package io.github.qa.foundry.app;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.runtime.Startup;
import java.io.IOException;
import java.net.URI;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Arrays;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * Foundry does not start when its Microcks service account would send its
 * secret to a plain HTTP token endpoint: the composition root builds the
 * Microcks connector at start-up, not on the first call.
 */
class MicrocksStartupTest {
   private static final String SECRET = "foundry-reader-secret";

   @Test
   void theMicrocksConnectorIsBuiltWhenFoundryStarts() {
      assertTrue(Arrays.stream(FoundryApp.class.getDeclaredMethods())
            .filter(method -> method.getName().equals("microcksContracts"))
            .allMatch(method -> method.isAnnotationPresent(Startup.class)));
   }

   @Test
   void aSecretForAPlainHttpTokenEndpointStopsTheStartWithoutShowingTheSecret(@TempDir Path folder) throws IOException {
      Path secret = Files.writeString(folder.resolve("client-secret"), SECRET);

      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().microcksContracts(Optional.of("https://microcks.example.com"), Duration.ofSeconds(2),
                  "foundry-reader", Optional.of(secret),
                  Optional.of(URI.create("http://sso.example.com/realms/microcks/protocol/openid-connect/token")),
                  URI.create("https://api.github.com"), URI.create("https://dev.azure.com")));

      assertTrue(refusal.getMessage().contains("https"), refusal.getMessage());
      assertFalse(refusal.getMessage().contains(SECRET), refusal.getMessage());
   }
}
