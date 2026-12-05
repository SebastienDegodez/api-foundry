package io.github.qa.foundry.app.review;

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
 * administrator's binding of payments/order-api to auto-merge-team alone: its
 * own repository, the only kind Foundry may merge into (E4.3); and a decision
 * journal of its own, so that the screens read only the decisions of the class
 * that starts it.
 */
public class AutomaticMergeSimulation implements QuarkusTestResourceLifecycleManager {
   private final GitHubSimulation gitHub = new GitHubSimulation();

   @Override
   public Map<String, String> start() {
      Map<String, String> properties = new HashMap<>(gitHub.start());
      properties.put("foundry.github.team-bindings", bindings());
      try {
         properties.put("foundry.decisions.directory",
               Files.createTempDirectory(Path.of("target"), "merge-decisions").toString());
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory of the automatic merge tests", e);
      }
      return properties;
   }

   /** The administrator's bindings this simulation starts the application with. */
   String bindings() {
      return "auto-merge-team=payments/order-api";
   }

   @Override
   public void stop() {
      gitHub.stop();
   }

   /**
    * The same simulation for the browser journey alone: an application and a
    * journal of its own, whose screens read only the journey's decisions.
    */
   public static final class Journey extends AutomaticMergeSimulation {
   }

   /**
    * payments/order-api bound to auto-merge-team and to payments-team too: a
    * repository of two teams, never merged automatically.
    */
   public static final class Shared extends AutomaticMergeSimulation {
      @Override
      String bindings() {
         return "auto-merge-team=payments/order-api,payments-team=payments/order-api";
      }
   }
}
