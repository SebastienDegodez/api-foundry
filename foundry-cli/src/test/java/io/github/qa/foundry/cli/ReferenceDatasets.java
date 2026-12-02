package io.github.qa.foundry.cli;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;

/**
 * The reference datasets of the CLI tests
 * ({@code src/test/resources/reference}) and Karim's team space, copied for
 * each test into a folder of its own whose name is the team space
 * ({@code payments-team}): its {@code .foundry/config.yaml} holds the seed 4211
 * and the PR language {@code fr}.
 */
final class ReferenceDatasets {
   static final Path RESOURCES = Path.of("src", "test", "resources").toAbsolutePath();
   static final String SUMMARY_FR = "6/6 opérations avec un nominal, 4/6 avec une erreur";

   private ReferenceDatasets() {
   }

   /**
    * The contract of a reference dataset:
    * {@code reference/<dataset>/openapi.yaml}.
    */
   static Path contract(String dataset) {
      return RESOURCES.resolve("reference").resolve(dataset).resolve("openapi.yaml");
   }

   /** Karim's team space, copied under {@code directory}. */
   static Path teamSpace(Path directory) throws IOException {
      Path teamSpace = directory.resolve("payments-team");
      Path foundry = Files.createDirectories(teamSpace.resolve(".foundry"));
      Files.copy(RESOURCES.resolve("team-spaces/payments-team/.foundry/config.yaml"), foundry.resolve("config.yaml"));
      return teamSpace;
   }
}
