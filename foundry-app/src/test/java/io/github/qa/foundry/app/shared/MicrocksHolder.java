package io.github.qa.foundry.app.shared;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;
import org.testcontainers.utility.DockerImageName;

/**
 * One Microcks container per test JVM, started on first use and shared by every
 * integration test that needs Microcks: the health tests point Foundry's
 * Microcks reachability check at it (as a test resource), the LLM simulation
 * tests import the generated APIExamples into it and call its mocks.
 */
public final class MicrocksHolder implements QuarkusTestResourceLifecycleManager {
   private static final DockerImageName IMAGE = DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native");
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(IMAGE);

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }

   /** The shared Microcks, started on the first call. */
   public static synchronized MicrocksContainer microcks() {
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
      }
      return MICROCKS;
   }

   public static void pause() {
      MICROCKS.getDockerClient().pauseContainerCmd(MICROCKS.getContainerId()).exec();
   }

   public static void resume() {
      MICROCKS.getDockerClient().unpauseContainerCmd(MICROCKS.getContainerId()).exec();
   }
}
