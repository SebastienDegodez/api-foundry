package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.microcks.testcontainers.model.TestRequest;
import io.github.microcks.testcontainers.model.TestResult;
import io.github.microcks.testcontainers.model.TestRunnerType;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import org.junit.jupiter.api.AfterAll;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.testcontainers.utility.DockerImageName;

/**
 * AC-03 (#31, E1.6, principle 7 of the PRD) with a real Microcks: the Order API
 * 1.0 contract is imported there and read by the CLI from it
 * ({@code microcks:Order API:1.0}); its implementation, a Microcks mock that
 * answers an object where the contract declares an array, fails Microcks'
 * conformance test run with the very examples the CLI wrote. The CLI's exit
 * code stays 0: it reflects the artefacts only.
 */
class PipelineImplementationIT {
   private static final DockerImageName IMAGE = DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native");
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(IMAGE);

   @TempDir
   Path workspace;

   @BeforeAll
   static void importTheContractAndItsImplementation() throws Exception {
      MICROCKS.start();
      MICROCKS.importAsMainArtifact(ReferenceDatasets.contract("order-api-1.0").toFile());
      MICROCKS.importAsMainArtifact(ReferenceDatasets.contract("order-api-implementation").toFile());
   }

   @AfterAll
   static void stopMicrocks() {
      MICROCKS.stop();
   }

   // S3_Le pipeline de Karim réussit sur des artefacts valides malgré une
   // implémentation non conforme
   @Test
   void s3ThePipelineSucceedsOnValidArtefactsDespiteANonConformingImplementation() throws Exception {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");

      CliRun run = CliRun.of("generate", "--contract", "microcks:Order API:1.0", "--microcks-url",
            MICROCKS.getHttpEndpoint(), "--team-space", teamSpace.toString(), "--output-directory", output.toString(),
            "--language", "fr");

      Path examples = output.resolve("examples/order-api-1.0.examples.yaml");
      assertTrue(Files.isRegularFile(examples), run.errors() + run.output());
      MICROCKS.importAsSecondaryArtifact(examples.toFile());
      TestResult conformance = MICROCKS.testEndpoint(
            new TestRequest.Builder().serviceId("Order API:1.0").runnerType(TestRunnerType.OPEN_API_SCHEMA.name())
                  .testEndpoint("http://localhost:8080/rest/Order+API+implementation/1.0")
                  .timeout(Duration.ofSeconds(5)).build());
      assertFalse(conformance.isSuccess(), "Microcks finds the implementation non-conforming");
      assertFalse(conformance.getTestCaseResults().isEmpty(), "Microcks tested the generated examples");
      assertEquals(0, run.exitCode(), run.errors() + run.output());
   }
}
