package io.github.qa.foundry.app.health;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;
import org.testcontainers.utility.DockerImageName;

/**
 * One Microcks container per test JVM, started on first use; the test resource
 * points Foundry's Microcks reachability check at it.
 */
public final class MicrocksHolder implements QuarkusTestResourceLifecycleManager {
   private static final DockerImageName IMAGE = DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native");

   static final MicrocksContainer MICROCKS = new MicrocksContainer(IMAGE);

   @Override
   public Map<String, String> start() {
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
      }
      return Map.of("foundry.microcks.url", MICROCKS.getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }

   static void pause() {
      MICROCKS.getDockerClient().pauseContainerCmd(MICROCKS.getContainerId()).exec();
   }

   static void resume() {
      MICROCKS.getDockerClient().unpauseContainerCmd(MICROCKS.getContainerId()).exec();
   }
}
