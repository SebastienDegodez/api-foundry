package io.github.qa.foundry.app.github;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.Map;

/**
 * GitHub simulated by a real Microcks in a container (PRD §11 Tests): GitHub's
 * official description, {@code github/api.github.com.2022-11-28.yaml} kept as
 * published, is imported once with the dispatchers
 * ({@code github/github-metadata.yaml}) and the answers
 * ({@code github/github-examples.yaml}) of the simulation, and Foundry is
 * pointed at its mock as its GitHub API, as the GitHub App {@value #APP_ID}
 * with a key generated for the test. No hand-made HTTP server: every answer is
 * Microcks', and JS dispatchers check every write Foundry sends. Imported once
 * per test JVM into the shared open Microcks ({@link MicrocksHolder}, JVM
 * image: the JS dispatchers of the native image crash it under these exchanges,
 * a segmentation fault in its JavaScript engine), under its own service name.
 * The only state its dispatchers keep, the contract on main the tests push, is
 * given back at the start of every test class that uses it.
 */
public final class GitHubSimulation implements QuarkusTestResourceLifecycleManager {
   /** The service name and version of GitHub's official description. */
   public static final String SERVICE = "GitHub v3 REST API";
   public static final String VERSION = "1.1.4";
   private static final Path DESCRIPTIONS = Path.of("src/test/resources/github");
   public static final String APP_ID = "123456";

   @Override
   public Map<String, String> start() {
      reset();
      return Map.of("foundry.github.url", url().toString(), "foundry.github-app.id", APP_ID,
            "foundry.github-app.private-key-path", GitHubAppKeys.pkcs1File().toString());
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }

   /** The simulated GitHub API's base URL, its description imported once. */
   public static URI url() {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      SharedContainers.once("github-simulation.imported", () -> {
         try {
            microcks.importAsMainArtifact(DESCRIPTIONS.resolve("api.github.com.2022-11-28.yaml").toFile());
            microcks.importAsSecondaryArtifact(DESCRIPTIONS.resolve("github-metadata.yaml").toFile());
            microcks.importAsSecondaryArtifact(DESCRIPTIONS.resolve("github-examples.yaml").toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the GitHub simulation into Microcks", e);
         }
      });
      // Microcks names the API in the path with « + » between words.
      return URI.create(microcks.getRestMockEndpoint(SERVICE, VERSION).replace(" ", "+"));
   }

   /**
    * Gives main its contract back, as the tests that push to it do when they end:
    * the dispatchers' store of the shared Microcks forgets what a test class
    * before this one pushed.
    */
   public static void reset() {
      HttpRequest revert = HttpRequest.newBuilder(URI.create(url() + "/repos/payments/order-api/contents/openapi.yaml"))
            .header("Content-Type", "application/json")
            .PUT(HttpRequest.BodyPublishers.ofString("{\"message\":\"Revert Order API on main\",\"branch\":\"main\"}"))
            .build();
      try {
         int status = HttpClient.newHttpClient().send(revert, HttpResponse.BodyHandlers.discarding()).statusCode();
         if (status != 200) {
            throw new IllegalStateException("the GitHub simulation did not give main back: " + status);
         }
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (InterruptedException e) {
         Thread.currentThread().interrupt();
         throw new IllegalStateException(e);
      }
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
