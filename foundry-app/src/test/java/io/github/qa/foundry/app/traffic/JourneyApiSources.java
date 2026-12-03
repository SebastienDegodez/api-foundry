package io.github.qa.foundry.app.traffic;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The sources of {@link OwnedApiSources}, for the browser journey alone: the
 * application it starts receives only the traffic the journey exports, so that
 * the screen reads its exact report.
 */
public final class JourneyApiSources implements QuarkusTestResourceLifecycleManager {
   @Override
   public Map<String, String> start() {
      return new OwnedApiSources().start();
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }
}
