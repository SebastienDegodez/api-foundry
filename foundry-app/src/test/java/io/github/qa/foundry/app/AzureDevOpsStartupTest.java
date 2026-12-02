package io.github.qa.foundry.app;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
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
 * Foundry does not start with a bad Azure DevOps configuration (E1.1, E1.5):
 * the composition root builds the Azure DevOps access at start-up and refuses a
 * token file that is missing or holds no token (naming the path, never the
 * content), an unknown token kind, and a URL that would send the token over
 * plain HTTP.
 */
class AzureDevOpsStartupTest {
   private static final URI AZURE_DEVOPS = URI.create("https://dev.azure.com");
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final String TOKEN = "a-secret-personal-access-token";

   @Test
   void theAzureDevOpsAccessIsBuiltWhenFoundryStarts() {
      assertTrue(Arrays.stream(FoundryApp.class.getDeclaredMethods())
            .filter(method -> method.getName().equals("azureDevOpsAccess"))
            .allMatch(method -> method.isAnnotationPresent(Startup.class)));
   }

   @Test
   void withoutATokenFileFoundryStartsWithoutAzureDevOps() {
      assertDoesNotThrow(() -> new FoundryApp().azureDevOpsAccess(AZURE_DEVOPS, TIMEOUT, Optional.empty(), "pat"));
   }

   @Test
   void aTokenFileFoundryCannotReadStopsTheStartNamingThePath(@TempDir Path folder) {
      Path missing = folder.resolve("token");

      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().azureDevOpsAccess(AZURE_DEVOPS, TIMEOUT, Optional.of(missing), "pat"));

      assertTrue(refusal.getMessage().contains(missing.toString()), refusal.getMessage());
   }

   @Test
   void anEmptyTokenFileStopsTheStart(@TempDir Path folder) throws IOException {
      Path empty = Files.writeString(folder.resolve("token"), " \n");

      assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().azureDevOpsAccess(AZURE_DEVOPS, TIMEOUT, Optional.of(empty), "pat"));
   }

   @Test
   void anUnknownTokenKindStopsTheStartWithoutShowingTheToken(@TempDir Path folder) throws IOException {
      Path token = Files.writeString(folder.resolve("token"), TOKEN);

      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().azureDevOpsAccess(AZURE_DEVOPS, TIMEOUT, Optional.of(token), "password"));

      assertTrue(refusal.getMessage().contains("foundry.azure-devops.token-kind"), refusal.getMessage());
      assertFalse(refusal.getMessage().contains(TOKEN), refusal.getMessage());
   }

   @Test
   void aPlainHttpAzureDevOpsUrlStopsTheStart(@TempDir Path folder) throws IOException {
      Path token = Files.writeString(folder.resolve("token"), TOKEN);

      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class, () -> new FoundryApp()
            .azureDevOpsAccess(URI.create("http://tfs.example.com/tfs"), TIMEOUT, Optional.of(token), "bearer"));

      assertTrue(refusal.getMessage().contains("https"), refusal.getMessage());
      assertFalse(refusal.getMessage().contains(TOKEN), refusal.getMessage());
   }
}
