package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTimeoutPreemptively;
import static org.junit.jupiter.api.Assumptions.assumeTrue;

import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles.DeclaredLink;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import java.util.SequencedMap;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The links a team declares in {@code .foundry/dictionaries/links.yaml} (E3.4),
 * and that file left out of the value dictionaries.
 */
class FileSystemTeamLinksTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   @TempDir
   Path directory;

   @Test
   void readsEachLinkWithItsParametersInFileOrder() throws IOException {
      write("""
            links:
              - operation: POST /orders/{orderId}/payments
                target: GET /payments/{paymentId}
                parameters:
                  paymentId: $response.body#/paymentId
                  at: 12
              - operation: POST /orders
                target: [not, a, text]
                parameters:
                  orderId: {nested: value}
              - operation: POST /carts
            """);

      assertEquals(List.of(
            new DeclaredLink("POST /orders/{orderId}/payments", "GET /payments/{paymentId}",
                  parameters("paymentId", "$response.body#/paymentId", "at", "12")),
            new DeclaredLink("POST /orders", "", parameters("orderId", "")),
            new DeclaredLink("POST /carts", "", parameters())), new FileSystemTeamLinks(directory).links(TEAM));
   }

   @Test
   void noFileABrokenOneATooLargeOneOrOneOutsideTheTeamSpaceReadsAsNoLink() throws IOException {
      FileSystemTeamLinks links = new FileSystemTeamLinks(directory);
      assertEquals(List.of(), links.links(TEAM));

      write("links: [\n");
      assertEquals(List.of(), links.links(TEAM));

      String one = "links:\n  - {operation: POST /a, target: GET /b, parameters: {p: e}}\n#";
      write(one + "x".repeat(1_048_576 - one.length()));
      assertEquals(1, links.links(TEAM).size());
      write(one + "x".repeat(1_048_577 - one.length()));
      assertEquals(List.of(), links.links(TEAM));

      Path outside = Files.writeString(directory.resolve("links.yaml"),
            "links:\n  - operation: POST /a\n    target: GET /b\n    parameters:\n      p: e\n");
      Path file = directory.resolve("payments-team/.foundry/dictionaries/links.yaml");
      Files.delete(file);
      Files.createSymbolicLink(file, outside);
      assertEquals(List.of(), links.links(TEAM));

      Path inside = Files.writeString(file.resolveSibling("declared.txt"), Files.readString(outside));
      Files.delete(file);
      Files.createSymbolicLink(file, inside);
      assertEquals(List.of(), links.links(TEAM));
   }

   @Test
   void theLinksAreNoValueDictionary() throws IOException {
      write("links: []\n");
      Path dictionaries = directory.resolve("payments-team/.foundry/dictionaries");
      Files.writeString(dictionaries.resolve("cities.csv"), "city\nParis\n");

      FileSystemTeamFolder folder = new FileSystemTeamFolder(directory);
      assertEquals(List.of("cities.csv"),
            folder.readDictionaries(TEAM).stream().map(dictionary -> dictionary.name().value()).toList());
      assertEquals(List.of(new DictionaryName("cities.csv")), folder.dictionaries(TEAM));
      assertEquals(Optional.empty(), folder.dictionaryText(TEAM, new DictionaryName("links.yaml")));
   }

   @Test
   void aNamedPipeOrAFolderReadsAsNoLinkAtOnce() throws Exception {
      Path dictionaries = Files.createDirectories(directory.resolve("payments-team/.foundry/dictionaries"));
      Files.createDirectories(dictionaries.resolve("links.yaml"));
      assertEquals(List.of(), new FileSystemTeamLinks(directory).links(TEAM));
      Files.delete(dictionaries.resolve("links.yaml"));
      Path mkfifo = Path.of("/usr/bin/mkfifo");
      assumeTrue(Files.isExecutable(mkfifo), "mkfifo is available");
      org.junit.jupiter.api.Assumptions
            .assumeTrue(new ProcessBuilder(mkfifo.toString(), dictionaries.resolve("links.yaml").toString()).start()
                  .waitFor() == 0);

      assertEquals(List.of(),
            assertTimeoutPreemptively(Duration.ofMillis(500), () -> new FileSystemTeamLinks(directory).links(TEAM)));
   }

   private void write(String content) throws IOException {
      Path dictionaries = Files.createDirectories(directory.resolve("payments-team/.foundry/dictionaries"));
      Files.writeString(dictionaries.resolve("links.yaml"), content);
   }

   private static SequencedMap<String, String> parameters(String... written) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      for (int at = 0; at < written.length; at += 2) {
         parameters.put(written[at], written[at + 1]);
      }
      return parameters;
   }
}
