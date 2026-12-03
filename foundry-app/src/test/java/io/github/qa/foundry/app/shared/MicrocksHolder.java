package io.github.qa.foundry.app.shared;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The one open Microcks (JVM image) of the test JVM, started on first use and
 * shared by every integration test that needs Microcks without authentication:
 * the health tests point Foundry's Microcks reachability check at it (as a test
 * resource), the Microcks contract and LLM simulation tests import their
 * contracts and APIExamples into it and call its mocks, and the simulations of
 * GitHub ({@code GitHubSimulation}) and Azure DevOps
 * ({@code AzureDevOpsSimulation}) are imported into it. Every artifact has a
 * service name and version of its own, so the tests do not see each other's.
 * See {@link SharedContainers} for why it is not a {@code static} container.
 */
public final class MicrocksHolder implements QuarkusTestResourceLifecycleManager {

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   /** The shared Microcks, started on the first call in the JVM. */
   public static SharedMicrocks microcks() {
      return SharedMicrocks.of("open", SharedMicrocks::jvm);
   }

   public static void pause() {
      microcks().pause();
   }

   public static void resume() {
      microcks().resume();
   }
}
