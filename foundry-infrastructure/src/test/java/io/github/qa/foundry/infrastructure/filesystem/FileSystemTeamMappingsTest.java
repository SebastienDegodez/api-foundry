package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/** The section gherkin of .foundry/mappings.yaml (story #18, PRD §10, §14). */
class FileSystemTeamMappingsTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("qa-team");

   @TempDir
   Path directory;

   @Test
   void readsTheScenarioReferencesAndTheStepPatternsInFileOrder() throws IOException {
      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"), """
            gherkin:
              scenarios:
                - ref: features/pastry.feature#commander-un-millefeuille
                  operation: GET /pastry/{name}
              steps:
                - pattern: "Claire commande un {name} taille {size}"
                  operation: POST /orders
                - pattern: "Claire paie"
                - operation: POST /payments
            """);

      assertEquals(new GherkinMappings(
            List.of(new GherkinMapping("features/pastry.feature#commander-un-millefeuille",
                  new OperationKey("GET /pastry/{name}"))),
            List.of(new GherkinMapping("Claire commande un {name} taille {size}", new OperationKey("POST /orders")))),
            new FileSystemTeamMappings(directory).gherkin(TEAM));
   }

   @Test
   void noFileOrNoSectionReadsAsNoMapping() throws IOException {
      assertEquals(GherkinMappings.none(), new FileSystemTeamMappings(directory).gherkin(TEAM));

      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"), "flows: []\n");

      assertEquals(GherkinMappings.none(), new FileSystemTeamMappings(directory).gherkin(TEAM));
   }
}
