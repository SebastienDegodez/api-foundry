package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTimeoutPreemptively;
import static org.junit.jupiter.api.Assumptions.assumeTrue;

import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles.DeclaredTransition;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import java.io.IOException;
import java.nio.file.Files;
import java.time.Duration;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The transitions a team declares in
 * {@code .foundry/dictionaries/transitions.yaml} (E3.5, §14), and that file
 * left out of the value dictionaries.
 */
class FileSystemTeamTransitionsTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("orders-team");

   @TempDir
   Path directory;

   @Test
   void readsEachTransitionInFileOrder() throws IOException {
      write("""
            transitions:
              - field: status
                from: PENDING
                to: PAID
              - field: status
                from: [not, a, text]
                to: 12
              - field: status
            """);

      assertEquals(
            List.of(new DeclaredTransition("status", "PENDING", "PAID"), new DeclaredTransition("status", "", "12"),
                  new DeclaredTransition("status", "", "")),
            new FileSystemTeamTransitions(directory).transitions(TEAM));
   }

   @Test
   void noFileABrokenOneATooLargeOneOrOneOutsideTheTeamSpaceReadsAsNoTransition() throws IOException {
      FileSystemTeamTransitions transitions = new FileSystemTeamTransitions(directory);
      assertEquals(List.of(), transitions.transitions(TEAM));

      write("transitions: [\n");
      assertEquals(List.of(), transitions.transitions(TEAM));

      String one = "transitions:\n  - {field: status, from: PENDING, to: PAID}\n#";
      write(one + "x".repeat(1_048_576 - one.length()));
      assertEquals(1, transitions.transitions(TEAM).size());
      write(one + "x".repeat(1_048_577 - one.length()));
      assertEquals(List.of(), transitions.transitions(TEAM));

      Path outside = Files.writeString(directory.resolve("transitions.yaml"),
            "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");
      Path file = directory.resolve("orders-team/.foundry/dictionaries/transitions.yaml");
      Files.delete(file);
      Files.createSymbolicLink(file, outside);
      assertEquals(List.of(), transitions.transitions(TEAM));

      Files.delete(file);
      Files.createDirectory(file);
      assertEquals(List.of(), transitions.transitions(TEAM));
   }

   @Test
   void aFolderWhoseRealPathLeavesTheTeamSpaceReadsAsNoTransition() throws IOException {
      Path elsewhere = Files.createDirectories(directory.resolve("elsewhere"));
      Files.writeString(elsewhere.resolve("transitions.yaml"),
            "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");
      Path foundry = Files.createDirectories(directory.resolve("orders-team/.foundry"));
      Files.createSymbolicLink(foundry.resolve("dictionaries"), elsewhere);

      assertEquals(List.of(), new FileSystemTeamTransitions(directory).transitions(TEAM));
   }

   @Test
   void aNamedPipeReadsAsNoTransition() throws Exception {
      Path mkfifo = Path.of("/usr/bin/mkfifo");
      assumeTrue(Files.isExecutable(mkfifo), "mkfifo is available");
      Path dictionaries = Files.createDirectories(directory.resolve("orders-team/.foundry/dictionaries"));
      Process fifo = new ProcessBuilder(mkfifo.toString(), dictionaries.resolve("transitions.yaml").toString()).start();
      assumeTrue(fifo.waitFor() == 0, "mkfifo is available");

      assertEquals(List.of(), assertTimeoutPreemptively(Duration.ofSeconds(5),
            () -> new FileSystemTeamTransitions(directory).transitions(TEAM)));
   }

   @Test
   void theTransitionsAreNoValueDictionary() throws IOException {
      write("transitions: []\n");
      Path dictionaries = directory.resolve("orders-team/.foundry/dictionaries");
      Files.writeString(dictionaries.resolve("cities.csv"), "city\nParis\n");

      FileSystemTeamFolder folder = new FileSystemTeamFolder(directory);
      assertEquals(List.of("cities.csv"),
            folder.readDictionaries(TEAM).stream().map(dictionary -> dictionary.name().value()).toList());
      assertEquals(List.of(new DictionaryName("cities.csv")), folder.dictionaries(TEAM));
      assertEquals(Optional.empty(), folder.dictionaryText(TEAM, new DictionaryName("transitions.yaml")));
   }

   private void write(String content) throws IOException {
      Path dictionaries = Files.createDirectories(directory.resolve("orders-team/.foundry/dictionaries"));
      Files.writeString(dictionaries.resolve("transitions.yaml"), content);
   }
}
