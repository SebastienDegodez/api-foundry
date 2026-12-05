package io.github.qa.foundry.infrastructure.persistence.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.application.contract.port.AuditsKept;
import io.github.qa.foundry.domain.contract.AuditReport;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.AuditedRuleset;
import io.github.qa.foundry.domain.contract.DisabledRules;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.infrastructure.openapi.YamlContractOutlines;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The audits of a team space and the repository its git audits were read from
 * change together (E1.9, §11 Isolation): only the git source replaces that
 * repository, so that a git audit is always checked against the one it came
 * from. They survive a restart and every replica sharing the directory sees the
 * same ones (§11 Scalability).
 */
class FileContractAuditsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName FORMER = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName DECLARED = new RepositoryName(Forge.GITHUB, "payments/payment-api");

   @TempDir
   Path directory;

   private FileContractAudits audits;

   @BeforeEach
   void open() {
      audits = new FileContractAudits(directory);
   }

   @Test
   void aGitAuditKeepsTheRepositoryItWasReadFromUntilGitAnswersAgain() {
      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(FORMER), List.of(audited(SourceKind.GIT, "order.yaml")));
      audits.replace(PAYMENTS, SourceKind.MICROCKS, Optional.empty(),
            List.of(audited(SourceKind.MICROCKS, "Order API-1.0.yaml")));

      assertEquals(Optional.of(FORMER), audits.kept(PAYMENTS).readFrom());
      assertEquals(List.of("git:order.yaml", "microcks:Order API-1.0.yaml"), keys());

      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(DECLARED), List.of(audited(SourceKind.GIT, "pay.yaml")));

      assertEquals(Optional.of(DECLARED), audits.kept(PAYMENTS).readFrom());
      assertEquals(List.of("microcks:Order API-1.0.yaml", "git:pay.yaml"), keys());
   }

   @Test
   void gitAnsweringWithoutARepositoryForgetsItsAuditsAndTheRepository() {
      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(FORMER), List.of(audited(SourceKind.GIT, "order.yaml")));

      audits.replace(PAYMENTS, SourceKind.GIT, Optional.empty(), List.of());

      assertEquals(Optional.empty(), audits.kept(PAYMENTS).readFrom());
      assertEquals(List.of(), keys());
      assertEquals(Optional.empty(), audits.kept(new TeamSpaceId("claims-team")).readFrom());
   }

   @Test
   void theAuditsAndTheirFindingsSurviveARestart() {
      ContractAudited audited = audited(SourceKind.GIT, "order.yaml");
      assertFalse(audited.audit().report().findings().values().isEmpty(), "the audit must hold findings");
      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(FORMER), List.of(audited));

      AuditsKept kept = new FileContractAudits(directory).kept(PAYMENTS);

      assertEquals(new AuditsKept(List.of(audited), Optional.of(FORMER)), kept);
   }

   @Test
   void aTeamRulesetWithItsDisabledRulesSurvivesARestartWithoutRepository() {
      ContractAudited foundry = audited(SourceKind.MICROCKS, "Order API-1.0.yaml");
      ContractAudit audit = foundry.audit();
      ContractAudited team = new ContractAudited(new ContractAudit(audit.contract(),
            new AuditReport(new AuditedRuleset(new RuleIdentity("payments-team", 3),
                  new DisabledRules(List.of(new RuleIdentity("audit.examples", 1)))), audit.report().findings())),
            foundry.auditedAt());
      audits.replace(PAYMENTS, SourceKind.MICROCKS, Optional.empty(), List.of(team));

      assertEquals(new AuditsKept(List.of(team), Optional.empty()), new FileContractAudits(directory).kept(PAYMENTS));
   }

   @Test
   void twoReplicasSharingTheDirectoryKeepEachOthersAudits() {
      FileContractAudits other = new FileContractAudits(directory);

      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(FORMER), List.of(audited(SourceKind.GIT, "order.yaml")));
      other.replace(PAYMENTS, SourceKind.MICROCKS, Optional.empty(),
            List.of(audited(SourceKind.MICROCKS, "Order API-1.0.yaml")));

      assertEquals(List.of("git:order.yaml", "microcks:Order API-1.0.yaml"), keys());
      assertEquals(Optional.of(FORMER), other.kept(PAYMENTS).readFrom());
   }

   @Test
   void anUnreadableDocumentCountsAsNoAuditUntilTheNextOne() throws IOException {
      Path file = directory.resolve(PAYMENTS.value()).resolve("audits.json");
      Files.createDirectories(file.getParent());
      Files.writeString(file, "{\"audits\": [{\"api\": ");

      assertEquals(new AuditsKept(List.of(), Optional.empty()), audits.kept(PAYMENTS));

      audits.replace(PAYMENTS, SourceKind.GIT, Optional.of(FORMER), List.of(audited(SourceKind.GIT, "order.yaml")));

      assertEquals(List.of("git:order.yaml"), keys());
   }

   private List<String> keys() {
      return audits.kept(PAYMENTS).audits().stream().map(ContractAudited::key).toList();
   }

   private static ContractAudited audited(SourceKind source, String artifact) {
      ContractOutline outline = new YamlContractOutlines()
            .outline("openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.0'\npaths:\n  /orders:\n"
                  + "    post:\n      responses:\n        '201':\n          description: Created\n");
      return new ContractAudited(
            new ContractAudit(new AuditedContract(outline.api(), new ContractOrigin(source, artifact)),
                  Ruleset.foundry().audit(outline)),
            Instant.parse("2026-12-05T09:30:00.123Z"));
   }
}
