package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import io.github.qa.foundry.domain.teamcontext.TrafficMapping;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The sections gherkin and traffic of .foundry/mappings.yaml (PRD §10, §14,
 * E2.4).
 */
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

   @Test
   void readsTheTrafficEntriesInFileOrderSkipsEachBadOneAloneAndKeepsTheVersionAsWritten() throws IOException {
      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"), """
            traffic:
              - service: orders-svc
                api: Order API
                version: "1.3"
              - service: checkout-svc
                api: Payment API
              - service: [not, a, name]
                api: Shop API
                version: "1.0"
              - service: " api-pastry "
                api: API Pastry
                version: 2.0
              - not an entry
              - service: claims-svc
                api: {name: Claims API}
                version: "1.0"
              - service: ledger-svc
                api: Ledger API
                version: 1.10
            """);

      assertEquals(
            new TrafficMappings(List.of(new TrafficMapping("orders-svc", ApiIdentity.of("Order API", "1.3")),
                  new TrafficMapping("api-pastry", ApiIdentity.of("API Pastry", "2.0")),
                  new TrafficMapping("ledger-svc", ApiIdentity.of("Ledger API", "1.10")))),
            new FileSystemTeamMappings(directory).traffic(TEAM));
   }

   @Test
   void noFileNoSectionOrAnUnreadableFileReadsAsNoTrafficMapping() throws IOException {
      FileSystemTeamMappings mappings = new FileSystemTeamMappings(directory);
      assertEquals(TrafficMappings.none(), mappings.traffic(TEAM));

      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"), "gherkin: {}\n");
      assertEquals(TrafficMappings.none(), mappings.traffic(TEAM));

      Files.writeString(foundry.resolve("mappings.yaml"), "traffic: [ {service: orders-svc\n");
      assertEquals(TrafficMappings.none(), mappings.traffic(TEAM));
   }

   @Test
   void aFileLargerThanOneMebibyteReadsAsNoTrafficMapping() throws IOException {
      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"),
            "traffic:\n  - {service: orders-svc, api: Order API, version: \"1.3\"}\n#" + "x".repeat(1_048_576));

      assertEquals(TrafficMappings.none(), new FileSystemTeamMappings(directory).traffic(TEAM));
   }

   @Test
   void aFileLinkedOutOfTheTeamFolderReadsAsNoTrafficMapping() throws IOException {
      Path elsewhere = Files.writeString(
            Files.createDirectories(directory.resolve("shop-team/.foundry")).resolve("mappings.yaml"),
            "traffic:\n  - {service: shop-svc, api: Shop API, version: \"1.0\"}\n");
      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.createSymbolicLink(foundry.resolve("mappings.yaml"), elsewhere);

      assertEquals(TrafficMappings.none(), new FileSystemTeamMappings(directory).traffic(TEAM));
      assertEquals(1, new FileSystemTeamMappings(directory).traffic(new TeamSpaceId("shop-team")).values().size());
   }

   @Test
   void anUnreadableTooLargeOrForeignFileReadsAsNoGherkinMappingAndAnEntryThatIsNoTextIsSkipped() throws IOException {
      FileSystemTeamMappings mappings = new FileSystemTeamMappings(directory);
      Path foundry = Files.createDirectories(directory.resolve("qa-team/.foundry"));
      Files.writeString(foundry.resolve("mappings.yaml"), "gherkin: { steps: [ {pattern: Claire paie\n");
      assertEquals(GherkinMappings.none(), mappings.gherkin(TEAM));

      Files.writeString(foundry.resolve("mappings.yaml"),
            "gherkin:\n  steps:\n    - {pattern: Claire paie, operation: POST /payments}\n#" + "x".repeat(1_048_576));
      assertEquals(GherkinMappings.none(), mappings.gherkin(TEAM));

      Files.writeString(foundry.resolve("mappings.yaml"), """
            gherkin:
              steps:
                - pattern: [Claire, paie]
                  operation: POST /payments
                - pattern: Claire relit le paiement
                  operation: {verb: GET}
                - pattern: Claire paie la commande
                  operation: POST /orders/{orderId}/payments
            """);
      assertEquals(
            new GherkinMappings(List.of(), List.of(
                  new GherkinMapping("Claire paie la commande", new OperationKey("POST /orders/{orderId}/payments")))),
            mappings.gherkin(TEAM));

      Path elsewhere = Files.writeString(
            Files.createDirectories(directory.resolve("shop-team/.foundry")).resolve("mappings.yaml"),
            "gherkin:\n  steps:\n    - {pattern: Karim achète, operation: POST /carts}\n");
      Files.delete(foundry.resolve("mappings.yaml"));
      Files.createSymbolicLink(foundry.resolve("mappings.yaml"), elsewhere);
      assertEquals(GherkinMappings.none(), mappings.gherkin(TEAM));
   }
}
