package io.github.qa.foundry.app.traffic;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.Map;

/**
 * The sources of {@link OwnedApiSources} for the path pattern journey alone,
 * with a decisions directory of its own: the application it starts receives
 * only the traffic the journey exports and reads only the path decisions it
 * takes, run after run.
 */
public final class PathPatternSources implements QuarkusTestResourceLifecycleManager {
   @Override
   public Map<String, String> start() {
      Map<String, String> configuration = new HashMap<>(new OwnedApiSources().start());
      try {
         configuration.put("foundry.decisions.directory",
               Files.createTempDirectory(Path.of("target"), "path-decisions").toString());
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory of the path pattern journey", e);
      }
      return configuration;
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }
}
