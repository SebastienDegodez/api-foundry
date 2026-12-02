package io.github.qa.foundry.app.azuredevops;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.Map;
import org.testcontainers.utility.DockerImageName;

/**
 * Azure DevOps simulated by a real Microcks in a container (PRD §11 Tests): the
 * description of the Azure DevOps REST endpoints Foundry calls,
 * {@code azure-devops/azure-devops-rest-api.yaml}, is imported once, and
 * Foundry is pointed at its mock as its Azure DevOps URL, with the personal
 * access token {@value #WRITE_TOKEN} in a file. No hand-made HTTP server: every
 * answer is Microcks', and JS dispatchers check every request Foundry sends
 * (its token, path, query and body). Its own Microcks, on the JVM image: the JS
 * dispatchers of the native image crash it.
 */
public final class AzureDevOpsSimulation implements QuarkusTestResourceLifecycleManager {
   public static final String SERVICE = "Azure DevOps REST API";
   public static final String VERSION = "7.1";
   /** A personal access token with « Code (Read &amp; Write) ». */
   public static final String WRITE_TOKEN = "foundry-azure-devops-pat";
   /**
    * A personal access token with « Code (Read) » only: every write and every
    * evaluation of rights is 401.
    */
   public static final String READ_TOKEN = "foundry-azure-devops-read-pat";
   /** A service principal's bearer token, same rights as {@link #WRITE_TOKEN}. */
   public static final String BEARER_TOKEN = "foundry-azure-devops-bearer";
   /**
    * A personal access token with « Code (Read &amp; Write) » but without the
    * scope of security evaluations: the evaluation of rights is 401, the writes
    * pass.
    */
   public static final String CODE_TOKEN = "foundry-azure-devops-code-pat";
   /**
    * A personal access token Azure DevOps no longer accepts: every request gets
    * its sign-in page, 203 in HTML.
    */
   public static final String EXPIRED_TOKEN = "foundry-azure-devops-expired-pat";
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(DockerImageName
         .parse("microcks/microcks-uber:1.16.0").asCompatibleSubstituteFor("quay.io/microcks/microcks-uber"));
   private static boolean imported;

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.azure-devops.url", url().toString(), "foundry.azure-devops.token-path",
            tokenFile(WRITE_TOKEN).toString());
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM.
   }

   /** The simulated Azure DevOps base URL, its description imported once. */
   public static synchronized URI url() {
      MicrocksContainer microcks = MICROCKS;
      if (!microcks.isRunning()) {
         microcks.start();
      }
      if (!imported) {
         try {
            microcks
                  .importAsMainArtifact(Path.of("src/test/resources/azure-devops/azure-devops-rest-api.yaml").toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the Azure DevOps simulation into Microcks", e);
         }
         imported = true;
      }
      // Microcks names the API in the path with « + » between words.
      return URI.create(microcks.getRestMockEndpoint(SERVICE, VERSION).replace(" ", "+"));
   }

   /** A file holding this token, as a Secret mounted in the pod would. */
   public static Path tokenFile(String token) {
      try {
         Path file = Files.createTempFile("azure-devops-token-", "");
         file.toFile().deleteOnExit();
         return Files.writeString(file, token + "\n", StandardCharsets.UTF_8);
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }

   /**
    * How many calls the simulated Azure DevOps answered today, once Microcks has
    * counted every call sent before: the count is stable for a second.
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
      Long count = MICROCKS.getServiceInvocationsCount(SERVICE, VERSION);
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
