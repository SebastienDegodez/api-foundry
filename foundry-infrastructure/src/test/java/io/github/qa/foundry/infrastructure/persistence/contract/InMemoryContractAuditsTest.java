package io.github.qa.foundry.infrastructure.persistence.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.contract.AuditedContract;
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
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The audits of a team space and the repository its git audits were read from
 * change together (E1.9, §11 Isolation): only the git source replaces that
 * repository, so that a git audit is always checked against the one it came
 * from.
 */
class InMemoryContractAuditsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName FORMER = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName DECLARED = new RepositoryName(Forge.GITHUB, "payments/payment-api");

   private final InMemoryContractAudits audits = new InMemoryContractAudits();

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

   private List<String> keys() {
      return audits.kept(PAYMENTS).audits().stream().map(ContractAudited::key).toList();
   }

   private static ContractAudited audited(SourceKind source, String artifact) {
      ContractOutline outline = new YamlContractOutlines()
            .outline("openapi: 3.0.3\ninfo:\n  title: Order API\n  version: '1.0'\npaths: {}\n");
      return new ContractAudited(
            new ContractAudit(new AuditedContract(outline.api(), new ContractOrigin(source, artifact)),
                  Ruleset.foundry().audit(outline)),
            Instant.EPOCH);
   }
}
