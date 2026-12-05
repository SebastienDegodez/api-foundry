package io.github.qa.foundry.app.delivery;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.Map;

/**
 * GitHub simulated by the shared Microcks ({@link GitHubSimulation}), with the
 * administrator's bindings of every payments repository to delivery-team and,
 * more narrowly, of payments/claims-api to payments-team, its owner (API
 * ownership rule); and a decision journal of its own, so that the screens read
 * only the openings of the class that starts it (E1.5, E1.13, §11 Isolation).
 */
public class PullRequestSimulation implements QuarkusTestResourceLifecycleManager {
   private final GitHubSimulation gitHub = new GitHubSimulation();

   @Override
   public Map<String, String> start() {
      Map<String, String> properties = new HashMap<>(gitHub.start());
      properties.put("foundry.github.team-bindings", "delivery-team=payments/*,payments-team=payments/claims-api");
      try {
         properties.put("foundry.decisions.directory",
               Files.createTempDirectory(Path.of("target"), "pull-request-decisions").toString());
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory of the pull request tests", e);
      }
      return properties;
   }

   @Override
   public void stop() {
      gitHub.stop();
   }

   /**
    * The same simulation for the browser journey alone: an application and a
    * journal of its own.
    */
   public static final class Journey extends PullRequestSimulation {
   }
}
