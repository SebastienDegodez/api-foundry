package io.github.qa.foundry.application.design.query;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.ApiOwnerUnknown;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The API ownership rule on the contract of an imported API a generation from
 * scenarios names by its name and version (§11 Isolation): the owner of that
 * API decides, before its contract is read, whatever API its text describes.
 */
class RetrieveChangeableImportedContractHandlerTest {
   private static final ApiIdentity SHOP = ApiIdentity.of("Shop API", "1.0");
   private static final ApiIdentity CLAIMS = ApiIdentity.of("Claims API", "0.9");
   private static final ApiIdentity PAYMENT = ApiIdentity.of("Payment API", "2.1");
   private static final RepositoryName SHOP_REPOSITORY = new RepositoryName(Forge.GITHUB, "shop/shop-api");
   private static final RepositoryName CLAIMS_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/claims-api");
   // Microcks answers for Shop API a text that describes another API, which
   // Microcks does not hold: its owner must still be Shop API's.
   private static final ContractDocument SHOP_TEXT = new ContractDocument("shop.yaml", "title: Free API");
   private static final ContractDocument PAYMENT_TEXT = new ContractDocument("payment.yaml", "title: Payment API");

   private final List<ApiIdentity> read = new ArrayList<>();
   private final MicrocksContracts microcks = new MicrocksContracts() {
      @Override
      public List<ImportedApi> importedApis() {
         return List.of(new ImportedApi(SHOP, List.of(SHOP_REPOSITORY), List.of()),
               new ImportedApi(CLAIMS, List.of(), List.of(), List.of(CLAIMS_REPOSITORY)), ImportedApi.of(PAYMENT));
      }

      @Override
      public Optional<ContractDocument> contractOf(ApiIdentity api) {
         read.add(api);
         return Optional.of(api.equals(PAYMENT) ? PAYMENT_TEXT : SHOP_TEXT);
      }
   };
   private final RetrieveChangeableImportedContractHandler handler = new RetrieveChangeableImportedContractHandler(
         new ApiOwnership(microcks,
               new IdentifyRepositoryOwnerHandler(() -> new RepositoryOwners(
                     List.of(new TeamBinding(new TeamSpaceId("shop-team"), new RepositoryScope(Forge.GITHUB, "shop/*")),
                           new TeamBinding(new TeamSpaceId("payments-team"),
                                 new RepositoryScope(Forge.GITHUB, "payments/*")))))),
         new RetrieveImportedContractHandler(microcks));

   @Test
   void anotherTeamsApiIsRefusedBeforeItsContractIsRead() {
      assertThrows(ApiOwnedByAnotherTeam.class,
            () -> handler.handle(new RetrieveChangeableImportedContract(new TeamSpaceId("audit-team"), SHOP)));
      assertEquals(List.of(), read);
   }

   @Test
   void anApiOfUnknownOwnerIsRefusedToEveryTeam() {
      assertThrows(ApiOwnerUnknown.class,
            () -> handler.handle(new RetrieveChangeableImportedContract(new TeamSpaceId("payments-team"), CLAIMS)));
      assertEquals(List.of(), read);
   }

   @Test
   void itsOwnTeamAndAnyTeamForACommonApiReadTheContract() {
      assertEquals(SHOP_TEXT,
            handler.handle(new RetrieveChangeableImportedContract(new TeamSpaceId("shop-team"), SHOP)));
      assertEquals(PAYMENT_TEXT,
            handler.handle(new RetrieveChangeableImportedContract(new TeamSpaceId("audit-team"), PAYMENT)));
   }
}
