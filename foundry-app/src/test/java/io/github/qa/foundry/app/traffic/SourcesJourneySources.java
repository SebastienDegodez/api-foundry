package io.github.qa.foundry.app.traffic;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * API Pastry 2.0 in the shared Microcks, as {@link TrafficSources}, for the
 * browser journey alone: the application it starts receives only the pastry
 * session the journey exports, so that the screen reads its exact report.
 */
public final class SourcesJourneySources implements QuarkusTestResourceLifecycleManager {
   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", TrafficSources.microcks().getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }
}
