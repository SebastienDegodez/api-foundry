package io.github.qa.foundry.app;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.github.GitHubAppKeys;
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
 * Foundry does not start with a bad GitHub App configuration (E1.1, E1.5): the
 * composition root builds the GitHub access at start-up, refuses an App ID
 * without its key file, a key file holding no RSA key (naming the path, never
 * the content), and an API URL that would send the App's tokens over plain
 * HTTP.
 */
class GitHubStartupTest {
   private static final URI GITHUB = URI.create("https://api.github.com");
   private static final Duration TIMEOUT = Duration.ofSeconds(5);
   private static final String NOT_A_KEY = "not-an-rsa-key-but-a-secret";

   @Test
   void theGitHubAccessIsBuiltWhenFoundryStarts() {
      assertTrue(Arrays.stream(FoundryApp.class.getDeclaredMethods())
            .filter(method -> method.getName().equals("gitHubAccess"))
            .allMatch(method -> method.isAnnotationPresent(Startup.class)));
   }

   @Test
   void withoutAnAppIdFoundryStartsWithoutGitHub() {
      assertDoesNotThrow(() -> new FoundryApp().gitHubAccess(GITHUB, TIMEOUT, Optional.empty(), Optional.empty()));
   }

   @Test
   void anAppIdWithoutItsKeyFileStopsTheStart() {
      IllegalStateException refusal = assertThrows(IllegalStateException.class,
            () -> new FoundryApp().gitHubAccess(GITHUB, TIMEOUT, Optional.of("123456"), Optional.empty()));

      assertTrue(refusal.getMessage().contains("foundry.github-app.private-key-path"), refusal.getMessage());
   }

   @Test
   void aKeyFileWithoutAnRsaKeyStopsTheStartNamingThePathOnly(@TempDir Path folder) throws IOException {
      Path key = Files.writeString(folder.resolve("private-key.pem"), NOT_A_KEY);

      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().gitHubAccess(GITHUB, TIMEOUT, Optional.of("123456"), Optional.of(key)));

      assertTrue(refusal.getMessage().contains(key.toString()), refusal.getMessage());
      assertFalse(refusal.getMessage().contains(NOT_A_KEY), refusal.getMessage());
   }

   @Test
   void aPlainHttpGitHubUrlStopsTheStart() {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new FoundryApp().gitHubAccess(URI.create("http://github.example.com/api/v3"), TIMEOUT,
                  Optional.of("123456"), Optional.of(GitHubAppKeys.pkcs1File())));

      assertTrue(refusal.getMessage().contains("https"), refusal.getMessage());
   }
}
