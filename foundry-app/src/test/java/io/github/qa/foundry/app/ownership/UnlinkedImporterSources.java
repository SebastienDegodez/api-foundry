package io.github.qa.foundry.app.ownership;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.app.shared.MicrocksImporters.Importer;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.File;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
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
 * forgets the service it imported. Beside it, in the same Microcks, each
 * importer on the same host:
 * <ul>
 * <li>Draft API 1.0 ({@code draft-api.yaml}): an active importer of
 * payments/draft-api created and never run (no {@code serviceRefs}, no import
 * error);</li>
 * <li>an importer of payments/ghost-api whose import failed and whose file name
 * ({@code ghost-api.yaml}) no service carries;</li>
 * <li>Paused API 1.0 ({@code paused-api.yaml}): its importer of
 * payments/paused-api failed, then was switched off;</li>
 * <li>Handover API 1.0 ({@code handover-api.yaml}): a switched-off importer of
 * shipping/handover-api still names it, while its active importer of
 * payments/handover-api failed;</li>
 * <li>Handoff API 1.0 ({@code handoff-api.yaml}): a switched-off importer of
 * shipping/handoff-api still names it, while its active importer of
 * someone/handoff-api, a repository bound to no team, failed.</li>
 * </ul>
 */
public final class UnlinkedImporterSources implements QuarkusTestResourceLifecycleManager {
   public static final String GITHUB = "http://github.invalid";
   public static final String IMPORTER = GITHUB + "/repos/payments/claims-api/contents/claims-api-0.9.yaml";
   public static final String CLAIMS_CONTRACT = "reference/claims-api-0.9-ownership/claims-api-0.9.yaml";
   public static final String NEVER_RUN = GITHUB + "/repos/payments/draft-api/contents/draft-api.yaml";
   public static final String NO_SERVICE = GITHUB + "/repos/payments/ghost-api/contents/ghost-api.yaml";
   public static final String SWITCHED_OFF = GITHUB + "/repos/payments/paused-api/contents/paused-api.yaml";
   public static final String STOPPED_OTHER = GITHUB + "/repos/shipping/handover-api/contents/handover-api.yaml";
   public static final String FAILED_ACTIVE = GITHUB + "/repos/payments/handover-api/contents/handover-api.yaml";
   public static final String STOPPED_BOUND = GITHUB + "/repos/shipping/handoff-api/contents/handoff-api.yaml";
   public static final String FAILED_UNBOUND = GITHUB + "/repos/someone/handoff-api/contents/handoff-api.yaml";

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
            String url = microcks.getHttpEndpoint();
            Path contracts = Files.createTempDirectory("unlinked-importers");
            microcks.importAsMainArtifact(contract(contracts, "draft-api", "Draft API"));
            microcks.importAsMainArtifact(contract(contracts, "paused-api", "Paused API"));
            microcks.importAsMainArtifact(contract(contracts, "handover-api", "Handover API"));
            MicrocksImporters.create(url, NEVER_RUN, "Draft API importer");
            MicrocksImporters.create(url, NO_SERVICE, "Ghost API importer");
            MicrocksImporters.importAgain(url, NO_SERVICE);
            MicrocksImporters.declare(url, SWITCHED_OFF, "Paused API", "1.0");
            MicrocksImporters.importAgain(url, SWITCHED_OFF);
            MicrocksImporters.switchOff(url, SWITCHED_OFF);
            MicrocksImporters.declare(url, STOPPED_OTHER, "Handover API", "1.0", Importer.INACTIVE_MAIN);
            MicrocksImporters.declare(url, FAILED_ACTIVE, "Handover API", "1.0");
            MicrocksImporters.importAgain(url, FAILED_ACTIVE);
            microcks.importAsMainArtifact(contract(contracts, "handoff-api", "Handoff API"));
            MicrocksImporters.declare(url, STOPPED_BOUND, "Handoff API", "1.0", Importer.INACTIVE_MAIN);
            MicrocksImporters.declare(url, FAILED_UNBOUND, "Handoff API", "1.0");
            MicrocksImporters.importAgain(url, FAILED_UNBOUND);
         } catch (Exception e) {
            throw new IllegalStateException("import Claims API with an importer that then fails", e);
         }
      });
      return microcks;
   }

   /**
    * A one-operation OpenAPI contract of this API, version 1.0, in a file named
    * after it: Microcks takes the file name as the service's
    * {@code sourceArtifact}.
    */
   private static File contract(Path folder, String file, String title) throws IOException {
      Path contract = folder.resolve(file + ".yaml");
      Files.writeString(contract, "openapi: 3.0.3\ninfo:\n  title: " + title + "\n  version: \"1.0\"\npaths:\n  /"
            + file + ":\n    get:\n      responses:\n        '200':\n          description: OK\n");
      return contract.toFile();
   }
}
