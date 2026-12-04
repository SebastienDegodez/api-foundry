package io.github.qa.foundry.app.review;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.HashMap;
import java.util.Map;

/**
 * GitHub simulated by the shared Microcks ({@link GitHubSimulation}), with the
 * administrator's binding of payments/order-api to auto-merge-team and
 * payments-team: their own repository, the only kind Foundry may merge into
 * (E4.3).
 */
public final class AutomaticMergeSimulation implements QuarkusTestResourceLifecycleManager {
   private final GitHubSimulation gitHub = new GitHubSimulation();

   @Override
   public Map<String, String> start() {
      Map<String, String> properties = new HashMap<>(gitHub.start());
      properties.put("foundry.github.team-bindings",
            "auto-merge-team=payments/order-api,payments-team=payments/order-api");
      return properties;
   }

   @Override
   public void stop() {
      gitHub.stop();
   }
}
