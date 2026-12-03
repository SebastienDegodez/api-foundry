package io.github.qa.foundry.application.contract;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.query.AuditContract;
import io.github.qa.foundry.application.contract.query.AuditContractHandler;
import io.github.qa.foundry.application.contract.query.ContractAuditNotFound;
import io.github.qa.foundry.application.contract.query.RetrieveContractAudit;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import java.util.Optional;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DeclaredResponse;
import io.github.qa.foundry.domain.contract.DeclaredResponses;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.ResponseBody;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import org.junit.jupiter.api.Test;

/**
 * The audit of one contract text the CLI asks (E1.9, E1.6), and the refusal of
 * a contract key the team space has not audited (E1.9, §11 Isolation).
 */
class AuditContractTest {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final ContractOutline PAYMENT_API = new ContractOutline(ApiIdentity.of("Payment API", "2.1"),
         new OutlineBody(
               new OperationOutlines(List.of(
                     new OperationOutline(Location.of(Site.operation(new OperationKey("GET /payments/{paymentId}")), 8),
                           new DeclaredResponses(List.of(new DeclaredResponse("200", ResponseBody.WITH_EXAMPLE),
                                 new DeclaredResponse("404", ResponseBody.NONE)))))),
               new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));

   @Test
   void theCliAuditsOneContractTextUnderItsOrigin() {
      ContractOrigin origin = new ContractOrigin(SourceKind.FILE, "contracts/payment-api.yaml");

      ContractAudit audit = new AuditContractHandler(content -> PAYMENT_API, Ruleset.foundry())
            .handle(new AuditContract(origin, "payment-api.yaml"));

      assertEquals(List.of("Payment API 2.1", "file:contracts/payment-api.yaml", "foundry v1", "0"),
            List.of(audit.contract().api().displayName(), audit.contract().key(), audit.report().ruleset().text(),
                  String.valueOf(audit.report().findings().values().size())));
   }

   @Test
   void aContractKeyTheTeamSpaceHasNotAuditedIsNotFound() {
      ContractAudit audit = new AuditContractHandler(content -> PAYMENT_API, Ruleset.foundry())
            .handle(new AuditContract(new ContractOrigin(SourceKind.MICROCKS, "Payment API-2.1.yaml"), "payment"));
      List<ContractAudited> recorded = new ArrayList<>(List.of(new ContractAudited(audit, Instant.EPOCH)));
      ContractAudits audits = new ContractAudits() {
         @Override
         public void replace(TeamSpaceId teamSpaceId, SourceKind source, List<ContractAudited> audited) {
            recorded.addAll(audited);
         }

         @Override
         public List<ContractAudited> of(TeamSpaceId teamSpaceId) {
            return List.copyOf(recorded);
         }
      };
      MicrocksContracts microcks = new MicrocksContracts() {
         @Override
         public List<ImportedApi> importedApis() {
            return List.of(ImportedApi.of(PAYMENT_API.api()));
         }

         @Override
         public Optional<ContractDocument> contractOf(ApiIdentity api) {
            return Optional.empty();
         }
      };
      RetrieveContractAuditHandler retrieve = new RetrieveContractAuditHandler(new OwnedAudits(audits,
            new ApiOwnership(microcks, new IdentifyRepositoryOwnerHandler(RepositoryOwners::none))));

      assertEquals(audit,
            retrieve.handle(new RetrieveContractAudit(PAYMENTS_TEAM, "microcks:Payment API-2.1.yaml")).audit());
      assertThrows(ContractAuditNotFound.class,
            () -> retrieve.handle(new RetrieveContractAudit(PAYMENTS_TEAM, "git:payment-api.yaml")));
   }
}
