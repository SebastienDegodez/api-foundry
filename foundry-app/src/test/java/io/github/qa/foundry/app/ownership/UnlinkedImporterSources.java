package io.github.qa.foundry.app.ownership;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * An importer that lost its link to its API (API ownership rule, fail closed),
 * in a real Microcks in a container (native image, the one of the importer
 * tests): Claims API 0.9 is imported, its importer reading payments/claims-api
 * (bound to payments-team) is recorded with it, then Microcks runs that
 * importer again ({@code PUT /api/jobs/{id}/start}) as its scheduled refresh
 * does. Its URL is a file of the GitHub REST API Foundry is set to, on the
 * reserved host {@code github.invalid}, which never resolves: the import fails,
 * as with an unreachable repository or an expired token, without any call
 * leaving the machine, and Microcks keeps the job's URL, records the error and
 * forgets the service it imported.
 */
public final class UnlinkedImporterSources implements QuarkusTestResourceLifecycleManager {
   public static final String GITHUB = "http://github.invalid";
   public static final String IMPORTER = GITHUB + "/repos/payments/claims-api/contents/claims-api-0.9.yaml";
   public static final String CLAIMS_CONTRACT = "reference/claims-api-0.9-ownership/claims-api-0.9.yaml";

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.github.url", GITHUB,
            "foundry.github.team-bindings", "payments-team=payments/*,shipping-team=shipping/*");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   /** The Microcks of the importer tests, with the importer that lost its link. */
   public static SharedMicrocks microcks() {
      SharedMicrocks microcks = SharedMicrocks.of("importers", SharedMicrocks::nativeImage);
      SharedContainers.once("importers.unlinked", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(CLAIMS_CONTRACT).toFile());
            MicrocksImporters.declare(microcks.getHttpEndpoint(), IMPORTER, "Claims API", "0.9");
            MicrocksImporters.importAgain(microcks.getHttpEndpoint(), IMPORTER);
         } catch (Exception e) {
            throw new IllegalStateException("import Claims API with an importer that then fails", e);
         }
      });
      return microcks;
   }
}
