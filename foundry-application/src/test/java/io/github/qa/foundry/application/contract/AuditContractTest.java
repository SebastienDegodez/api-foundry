package io.github.qa.foundry.application.contract;

import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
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
   private static final RepositoryName PAYMENT_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/payment-api");
   private static final TeamSetups NO_SETUPS = new TeamSetups() {
      @Override
      public io.github.qa.foundry.domain.teamcontext.SetupState state(TeamSpaceId teamSpaceId) {
         throw new UnsupportedOperationException();
      }

      @Override
      public Optional<io.github.qa.foundry.domain.teamcontext.TeamSetup> setup(TeamSpaceId teamSpaceId) {
         return Optional.empty();
      }

      @Override
      public void record(TeamSpaceId teamSpaceId, io.github.qa.foundry.domain.teamcontext.TeamSetup setup) {
         throw new UnsupportedOperationException();
      }
   };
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
         public void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
               List<ContractAudited> audited) {
            recorded.addAll(audited);
         }

         @Override
         public List<ContractAudited> of(TeamSpaceId teamSpaceId) {
            return List.copyOf(recorded);
         }

         @Override
         public Optional<RepositoryName> readFrom(TeamSpaceId teamSpaceId) {
            return Optional.empty();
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
            new ApiOwnership(microcks, new IdentifyRepositoryOwnerHandler(RepositoryOwners::none)),
            new RetrieveDeclaredContractFilesHandler(NO_SETUPS),
            new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));

      assertEquals(audit,
            retrieve.handle(new RetrieveContractAudit(PAYMENTS_TEAM, "microcks:Payment API-2.1.yaml")).audit());
      assertThrows(ContractAuditNotFound.class,
            () -> retrieve.handle(new RetrieveContractAudit(PAYMENTS_TEAM, "git:payment-api.yaml")));
   }

   // API ownership rule: a saved audit of the team's repository stays the team's
   // only while the administrator's binding of that repository admits it
   @Test
   void aGitAuditOfARepositoryNowBoundToAnotherTeamIsNoLongerShown() {
      ContractAudits audits = gitAuditReadFrom(PAYMENT_REPOSITORY);
      OwnedAudits own = owned(audits, binding(PAYMENTS_TEAM, "payments/*"));
      OwnedAudits moved = owned(audits, binding(PAYMENTS_TEAM, "payments/*"),
            binding(new TeamSpaceId("orders-team"), "payments/payment-api"));

      assertEquals(List.of("git:payment-api.yaml"), own.overview(PAYMENTS_TEAM, List.of(), List.of()).contracts()
            .stream().map(summary -> summary.key()).toList());
      assertEquals("git:payment-api.yaml", own.one(PAYMENTS_TEAM, "git:payment-api.yaml").key());
      assertEquals(List.of(), moved.overview(PAYMENTS_TEAM, List.of(), List.of()).contracts());
      assertThrows(ContractAuditNotFound.class, () -> moved.one(PAYMENTS_TEAM, "git:payment-api.yaml"));
   }

   // §11 Isolation: a saved git audit is checked against the repository it was
   // read from, never against the one the team declares now; a team that
   // declared another repository, not read yet, sees none of the former's
   // audits, whoever owns it
   @Test
   void aGitAuditReadFromAnotherRepositoryThanTheDeclaredOneIsNotShown() {
      RepositoryName former = new RepositoryName(Forge.GITHUB, "orders/order-api");
      OwnedAudits ownsBoth = owned(gitAuditReadFrom(former), binding(PAYMENTS_TEAM, "payments/*"),
            binding(PAYMENTS_TEAM, "orders/*"));
      OwnedAudits ownsOnlyTheDeclared = owned(gitAuditReadFrom(former), binding(PAYMENTS_TEAM, "payments/*"),
            binding(new TeamSpaceId("orders-team"), "orders/*"));
      OwnedAudits neverRead = owned(gitAuditReadFrom(null), binding(PAYMENTS_TEAM, "payments/*"));

      for (OwnedAudits owned : List.of(ownsBoth, ownsOnlyTheDeclared, neverRead)) {
         assertEquals(List.of(), owned.overview(PAYMENTS_TEAM, List.of(), List.of()).contracts());
         assertThrows(ContractAuditNotFound.class, () -> owned.one(PAYMENTS_TEAM, "git:payment-api.yaml"));
      }
   }

   /**
    * One audit of {@code git:payment-api.yaml}, read from that repository (none:
    * no repository read).
    */
   private static ContractAudits gitAuditReadFrom(RepositoryName repository) {
      ContractAudit audit = new AuditContractHandler(content -> PAYMENT_API, Ruleset.foundry())
            .handle(new AuditContract(new ContractOrigin(SourceKind.GIT, "payment-api.yaml"), "payment"));
      return new ContractAudits() {
         @Override
         public void replace(TeamSpaceId teamSpaceId, SourceKind source, Optional<RepositoryName> readFrom,
               List<ContractAudited> audited) {
            throw new UnsupportedOperationException();
         }

         @Override
         public List<ContractAudited> of(TeamSpaceId teamSpaceId) {
            return List.of(new ContractAudited(audit, Instant.EPOCH));
         }

         @Override
         public Optional<RepositoryName> readFrom(TeamSpaceId teamSpaceId) {
            return Optional.ofNullable(repository);
         }
      };
   }

   /**
    * The audits as the team sees them, no API in Microcks, its declared repository
    * {@code payments/payment-api}, the administrator binding repositories so.
    */
   private static OwnedAudits owned(ContractAudits audits, TeamBinding... bindings) {
      MicrocksContracts noMicrocks = new MicrocksContracts() {
         @Override
         public List<ImportedApi> importedApis() {
            return List.of();
         }

         @Override
         public Optional<ContractDocument> contractOf(ApiIdentity api) {
            return Optional.empty();
         }
      };
      TeamSetups declared = new TeamSetups() {
         @Override
         public SetupState state(TeamSpaceId teamSpaceId) {
            throw new UnsupportedOperationException();
         }

         @Override
         public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
            return Optional
                  .of(new TeamSetup(new ContractSource(PAYMENT_REPOSITORY, new ContractFilePattern("**/*.yaml")),
                        new DeliveryPlan(DeliveryChannel.ZIP, Optional.empty())));
         }

         @Override
         public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
            throw new UnsupportedOperationException();
         }
      };
      return new OwnedAudits(audits,
            new ApiOwnership(noMicrocks,
                  new IdentifyRepositoryOwnerHandler(() -> new RepositoryOwners(List.of(bindings)))),
            new RetrieveDeclaredContractFilesHandler(declared),
            new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT));
   }

   private static TeamBinding binding(TeamSpaceId team, String pattern) {
      return new TeamBinding(team, new RepositoryScope(Forge.GITHUB, pattern));
   }
}
