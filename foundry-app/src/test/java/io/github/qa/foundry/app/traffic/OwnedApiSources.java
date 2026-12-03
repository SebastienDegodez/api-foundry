package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.audit.AuditSources;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contracts the traffic candidate tests match exchanges against (E2.3),
 * with an owner: those of the audit tests, shared and never stopped
 * ({@link AuditSources}): Order API 1.3 in Microcks and in the repository
 * payments/order-api the administrator binds to audit-team, whose GitHub
 * Microcks simulates ({@code GitHubSimulation}), so audit-team owns it; and
 * Payment API 2.1, in Microcks only, whose owner Foundry cannot tell. A class
 * of its own, so that the application these tests start keeps only the traffic
 * they send.
 */
public final class OwnedApiSources implements QuarkusTestResourceLifecycleManager {
   @Override
   public Map<String, String> start() {
      return new AuditSources().start();
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }
}
