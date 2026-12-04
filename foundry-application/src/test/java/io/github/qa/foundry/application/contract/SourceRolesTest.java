package io.github.qa.foundry.application.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.contract.query.AuditContract;
import io.github.qa.foundry.application.contract.query.AuditContractHandler;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.PrimarySource;
import java.time.Instant;
import java.util.List;
import java.util.Set;
import org.junit.jupiter.api.Test;

/**
 * The part of each source among the sources of its API (E2.4), by the API's
 * name and version: the team's repository is primary when the API is also in
 * Microcks, whose copy is then secondary, unless the team designates Microcks
 * primary; a file plays no part.
 */
class SourceRolesTest {
   @Test
   void theRepositoryIsPrimaryAndMicrocksSecondaryWhenTheApiIsInBoth() {
      assertEquals(List.of("secondary", "primary", "primary"), roles(audited(SourceKind.MICROCKS, "Order API", "1.3"),
            audited(SourceKind.GIT, "Order API", "1.3"), audited(SourceKind.MICROCKS, "Payment API", "2.1")));
   }

   @Test
   void aVersionOnlyOneSourceHoldsIsItsOwnPrimarySource() {
      assertEquals(List.of("primary", "no-microcks-copy"),
            roles(audited(SourceKind.MICROCKS, "Order API", "1.3"), audited(SourceKind.GIT, "Order API", "1.4")));
      assertEquals(List.of("primary", "no-microcks-copy"), roles(PrimarySource.MICROCKS,
            audited(SourceKind.MICROCKS, "Order API", "1.3"), audited(SourceKind.GIT, "Order API", "2.0")));
   }

   @Test
   void aRepositoryContractWithoutCopyInMicrocksSaysSoAndAFilePlaysNoPart() {
      assertEquals(List.of("no-microcks-copy", "", "primary"), roles(audited(SourceKind.GIT, "Claims API", "0.9"),
            audited(SourceKind.FILE, "Payment API", "2.1"), audited(SourceKind.MICROCKS, "Payment API", "2.1")));
   }

   @Test
   void microcksDesignatedPrimaryMakesTheRepositoryCopySecondary() {
      assertEquals(List.of("primary", "secondary", "no-microcks-copy"),
            roles(PrimarySource.MICROCKS, audited(SourceKind.MICROCKS, "Order API", "1.3"),
                  audited(SourceKind.GIT, "Order API", "1.3"), audited(SourceKind.GIT, "Claims API", "0.9")));
   }

   private static List<String> roles(ContractAudited... audits) {
      return roles(PrimarySource.GIT, audits);
   }

   private static List<String> roles(PrimarySource primary, ContractAudited... audits) {
      return AuditOverview.of(List.of(audits), List.of(), List.of(), Set.of(), primary).contracts().stream()
            .map(AuditOverview.AuditSummary::role).toList();
   }

   private static ContractAudited audited(SourceKind source, String name, String version) {
      ContractOutline outline = new ContractOutline(ApiIdentity.of(name, version),
            new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));
      return new ContractAudited(
            new AuditContractHandler(content -> outline, Ruleset.foundry())
                  .handle(new AuditContract(new ContractOrigin(source, name + "-" + version + ".yaml"), "contract")),
            Instant.EPOCH);
   }
}
