package io.github.qa.foundry.app.catalogue;

import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;

/**
 * What the Context, Sources and Overview screens read for
 * {@code catalogue-team} (E1.12, E5.3, E1.13): an administrator's binding of
 * one of the repositories the team names, and a decision journal of its own
 * that holds the pull requests Foundry delivered: one a person opened and the
 * team's rule merged, one a person opened and nobody merged, a correction and
 * an update of a contract.
 */
public class CatalogueSimulation implements QuarkusTestResourceLifecycleManager {
   static final String TEAM = "catalogue-team";
   private static final String ORDER_API = "https://github.com/payments/order-api/pull/";

   @Override
   public Map<String, String> start() {
      try {
         Path decisions = Files.createTempDirectory(Path.of("target"), "catalogue-decisions");
         Files.createDirectories(decisions.resolve(TEAM));
         Files.write(decisions.resolve(TEAM).resolve("decisions.jsonl"),
               List.of(
                     line("proposal-1", "PATCH /pastries/{name}", "nominal", "PULL_REQUEST_OPENED", ORDER_API + "42",
                           "karim", "2026-12-04T10:00:00Z"),
                     line("proposal-1", "PATCH /pastries/{name}", "nominal", "AUTOMATICALLY_MERGED",
                           ORDER_API + "42 · 9f2c1ab", "team rule", "2026-12-04T10:30:00Z"),
                     line("proposal-2", "GET /pastries", "nominal", "PULL_REQUEST_OPENED", ORDER_API + "45", "claire",
                           "2026-12-04T08:00:00Z")));
         Files.write(decisions.resolve(TEAM).resolve("contract-changes.jsonl"),
               List.of(change("correction", ORDER_API + "43", "ines", "2026-12-04T11:00:00Z"),
                     change("update", ORDER_API + "44", "ines", "2026-12-04T09:00:00Z")));
         return Map.of("foundry.decisions.directory", decisions.toString(), "foundry.github.team-bindings",
               TEAM + "=payments/order-api", "foundry.azure-devops.team-bindings", TEAM + "=contoso/Payments/*");
      } catch (IOException e) {
         throw new UncheckedIOException("seed the decision journal of " + TEAM, e);
      }
   }

   private static String change(String change, String address, String reviewer, String at) {
      return "{\"change\":\"" + change + "\",\"file\":\"openapi.yaml\",\"address\":\"" + address + "\",\"reviewer\":\""
            + reviewer + "\",\"deliveredAt\":\"" + at + "\"}";
   }

   private static String line(String proposal, String operation, String item, String decision, String reason,
         String reviewer, String at) {
      return "{\"proposalId\":\"" + proposal + "\",\"operation\":\"" + operation + "\",\"itemName\":\"" + item
            + "\",\"decision\":\"" + decision + "\",\"reason\":\"" + reason + "\",\"reviewer\":\"" + reviewer
            + "\",\"decidedAt\":\"" + at + "\"}";
   }

   @Override
   public void stop() {
      // the journal lives under target
   }
}
