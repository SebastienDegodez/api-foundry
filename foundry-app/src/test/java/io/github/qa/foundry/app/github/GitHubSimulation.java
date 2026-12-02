package io.github.qa.foundry.app.github;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.net.URI;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.Map;

/**
 * GitHub simulated by the shared containerised Microcks
 * ({@link MicrocksHolder}, PRD §11 Tests): the description of the GitHub REST
 * endpoints Foundry calls, {@code github/github-rest-api.yaml}, is imported
 * once, and Foundry is pointed at its mock as its GitHub API, as the GitHub App
 * {@value #APP_ID} with a key generated for the test. No hand-made HTTP server:
 * every answer is Microcks'.
 */
public final class GitHubSimulation implements QuarkusTestResourceLifecycleManager {
   public static final String SERVICE = "GitHub REST API";
   public static final String VERSION = "2022-11-28";
   public static final String APP_ID = "123456";
   private static boolean imported;

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.github.url", url().toString(), "foundry.github-app.id", APP_ID,
            "foundry.github-app.private-key-path", GitHubAppKeys.pkcs1File().toString());
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM.
   }

   /** The simulated GitHub API's base URL, its description imported once. */
   public static synchronized URI url() {
      MicrocksContainer microcks = MicrocksHolder.microcks();
      if (!imported) {
         try {
            microcks.importAsMainArtifact(Path.of("src/test/resources/github/github-rest-api.yaml").toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the GitHub simulation into Microcks", e);
         }
         imported = true;
      }
      // Microcks names the API in the path with « + » between words.
      return URI.create(microcks.getRestMockEndpoint(SERVICE, VERSION).replace(" ", "+"));
   }

   /**
    * How many calls the simulated GitHub answered today, once Microcks has counted
    * every call sent before: the count is stable for a second.
    */
   public static long settledCalls() {
      long count = calls();
      Instant deadline = Instant.now().plus(Duration.ofSeconds(10));
      while (Instant.now().isBefore(deadline)) {
         pause();
         long again = calls();
         if (again == count) {
            return count;
         }
         count = again;
      }
      return count;
   }

   private static long calls() {
      url();
      Long count = MicrocksHolder.microcks().getServiceInvocationsCount(SERVICE, VERSION);
      return count == null ? 0 : count;
   }

   private static void pause() {
      try {
         Thread.sleep(1000);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
   }
}
