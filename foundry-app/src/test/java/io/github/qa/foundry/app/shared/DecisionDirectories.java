package io.github.qa.foundry.app.shared;

import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;

/**
 * A decisions directory of its own for a test resource, under {@code target}:
 * what Foundry keeps there (journals, the last audits) survives the
 * application's restarts, so tests sharing a team space would otherwise see
 * each other's audits.
 */
public final class DecisionDirectories {
   private DecisionDirectories() {
   }

   public static String fresh(String name) {
      try {
         return Files.createTempDirectory(Path.of("target"), name).toString();
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory " + name, e);
      }
   }
}
