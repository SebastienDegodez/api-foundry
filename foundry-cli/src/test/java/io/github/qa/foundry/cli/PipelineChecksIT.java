package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.infrastructure.yaml.YamlApiExamplesWriter;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * AC-02 (#31, E1.6, E1.10) on the real CLI and its real checks: an invalid
 * artefact fails the pipeline with exit code 2, the failed check is named and
 * nothing is written. Foundry's own YAML writer cannot write an unknown
 * property, so the first case replaces it with a writer that appends one to
 * what the real writer wrote (the defect of example 2 of the story); the second
 * case is real data: a contract whose example is an AWS access key id.
 */
class PipelineChecksIT {
   @TempDir
   Path workspace;

   // S2_Le pipeline de Karim échoue en nommant le contrôle quand un fichier
   // APIExamples produit est invalide
   @Test
   void s2AnApiExamplesFileWithAnUnknownPropertyFailsThePipelineNamingItsCheck() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");
      ApiExamplesWriter real = new YamlApiExamplesWriter();
      ApiExamplesWriter withComment = (api, examples) -> real.write(api, examples) + "comment: generated\n";

      CliRun run = CliRun.with(new FoundryCli(withComment), "generate", "--contract",
            ReferenceDatasets.contract("order-api-1.0").toString(), "--team-space", teamSpace.toString(),
            "--output-directory", output.toString(), "--language", "fr");

      assertEquals(2, run.exitCode(), run.errors() + run.output());
      assertTrue(run.errors().contains("Contrôle en échec : APIExamples valides contre v1alpha1"), run.errors());
      assertTrue(run.errors().contains("comment"), run.errors());
      assertFalse(Files.exists(output), "nothing is written when a check fails");
   }

   // S2, on real data: the generated file copies the secret the contract holds
   @Test
   void s2ASecretCopiedFromTheContractFailsThePipelineNamingItsCheck() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("order-api-1.0-secret").toString(),
            "--team-space", teamSpace.toString(), "--output-directory", output.toString(), "--language", "fr");

      assertEquals(2, run.exitCode(), run.errors() + run.output());
      assertTrue(run.errors().contains("Contrôle en échec : Absence de secret"), run.errors());
      assertFalse(Files.exists(output), "nothing is written when a check fails");
   }
}
