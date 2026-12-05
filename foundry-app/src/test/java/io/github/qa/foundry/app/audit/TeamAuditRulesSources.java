package io.github.qa.foundry.app.audit;

import io.github.qa.foundry.app.shared.DecisionDirectories;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract sources of the team audit rules tests (E1.18, FR-118): the same
 * Microcks as {@link AuditSources}, with no team bound to the GitHub owner
 * {@code payments}, so that Order API 1.3, whose importer reads
 * payments/order-api, is common (API ownership rule) and every team space of
 * these tests audits it with its own rules.
 */
public final class TeamAuditRulesSources implements QuarkusTestResourceLifecycleManager {
   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", AuditSources.microcks().getHttpEndpoint(), "foundry.github.team-bindings",
            "shop-team=shop/*", "foundry.decisions.directory", DecisionDirectories.fresh("team-audit-rules"));
   }

   @Override
   public void stop() {
      // The Microcks of AuditSources is kept running for the JVM; Ryuk removes it at
      // exit.
   }
}
