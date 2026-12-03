package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.teamcontext.api.AuditRuleChoices;
import io.github.qa.foundry.application.teamcontext.api.AuditRulesNotReadable;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The team's audit rules, {@code .foundry/rules/audit.yaml} (E1.18, PRD §10):
 * its version, its sets and its levels as written; no file reads as none; a
 * file of another shape, or one that leaves the team space's folder, is refused
 * (§11 Isolation).
 */
class FileSystemTeamAuditRulesTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   @TempDir
   Path directory;

   @Test
   void readsTheVersionTheSetsAndTheLevelsAsWritten() throws IOException {
      write("""
            version: 3
            sets: [security]
            levels:
              audit.error-responses: warning
              audit.naming: disabled
            """);

      assertEquals(
            Optional.of(new AuditRuleChoices(3, List.of("security"),
                  Map.of("audit.error-responses", "warning", "audit.naming", "disabled"))),
            new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   @Test
   void noFileReadsAsNoneAndAFileWithoutVersionIsVersion1() throws IOException {
      assertEquals(Optional.empty(), new FileSystemTeamAuditRules(directory).read(TEAM));

      write("levels: {audit.naming: disabled}\n");

      assertEquals(Optional.of(new AuditRuleChoices(1, List.of(), Map.of("audit.naming", "disabled"))),
            new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "[security]\n", "version: 0\n", "version: two\n", "version: 1.5\n", "sets: security\n",
         "sets: [{a: b}]\n", "levels: [audit.naming]\n", "levels: {audit.naming: [off]}\n",
         "levels: {audit.naming: disabled\n", "version: 4294967297\n", "version: 2\nversion: 3\n",
         "levels:\n  audit.naming: disabled\n  audit.naming: warning\n"})
   void refusesAFileOfAnotherShape(String content) throws IOException {
      write(content);

      assertThrows(AuditRulesNotReadable.class, () -> new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   @Test
   void refusesAFileLinkedToAnotherTeamsFolder() throws IOException {
      Path claims = Files.createDirectories(directory.resolve("claims-team/.foundry/rules"));
      Files.writeString(claims.resolve("audit.yaml"), "version: 2\n");
      Path rules = Files.createDirectories(directory.resolve("payments-team/.foundry/rules"));
      Files.createSymbolicLink(rules.resolve("audit.yaml"), claims.resolve("audit.yaml"));

      assertThrows(AuditRulesNotReadable.class, () -> new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   @Test
   void refusesALinkToNothingRatherThanReadingItAsNoFile() throws IOException {
      Path rules = Files.createDirectories(directory.resolve("payments-team/.foundry/rules"));
      Files.createSymbolicLink(rules.resolve("audit.yaml"), rules.resolve("gone.yaml"));

      assertThrows(AuditRulesNotReadable.class, () -> new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   @Test
   void refusesAFileThatCannotBeReadInsteadOfFailing() throws IOException {
      Files.createDirectories(directory.resolve("payments-team/.foundry/rules/audit.yaml"));

      assertThrows(AuditRulesNotReadable.class, () -> new FileSystemTeamAuditRules(directory).read(TEAM));
   }

   private void write(String content) throws IOException {
      Path rules = Files.createDirectories(directory.resolve("payments-team/.foundry/rules"));
      Files.writeString(rules.resolve("audit.yaml"), content);
   }
}
