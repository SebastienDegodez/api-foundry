package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.RepositoryOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The owner of a repository when bindings overlap (API ownership rule): a
 * combinatorial sweep of the narrowest-binding rule the acceptance scenario
 * states with one example (Mandate 4: implementation-derived branches).
 */
class RepositoryOwnersTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId ORDERS = new TeamSpaceId("orders-team");
   private static final TeamSpaceId SHARED = new TeamSpaceId("shared-team");
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");

   @Test
   void theRepositoryBoundByNameBelongsToItsTeamWhateverTheOrder() {
      RepositoryOwners owners = new RepositoryOwners(List.of(binding(ORDERS, "payments/order-api"),
            binding(PAYMENTS, "payments/*"), binding(SHARED, "other/*")));

      assertEquals(ApiOwner.of(List.of(ORDERS)), owners.ownerOf(ORDER_API));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)),
            owners.ownerOf(new RepositoryName(Forge.GITHUB, "payments/claims-api")));
   }

   @Test
   void twoTeamsBoundAsNarrowlyBothOwnTheRepository() {
      RepositoryOwners owners = new RepositoryOwners(List.of(binding(PAYMENTS, "payments/order-api"),
            binding(ORDERS, "payments/order-api"), binding(SHARED, "payments/*")));

      assertEquals(List.of(ORDERS, PAYMENTS), owners.ownerOf(ORDER_API).teams());
   }

   @Test
   void noBindingLeavesTheRepositoryCommon() {
      assertEquals(ApiOwner.common(), RepositoryOwners.none().ownerOf(ORDER_API));
   }

   @Test
   void aCommonApiAdmitsEveryTeamAndAnOwnedOneOnlyItsOwn() {
      ApiIdentity api = ApiIdentity.of("Order API", "1.3");
      ApiOwner.common().requireChangeBy(ORDERS, api);
      ApiOwner.of(List.of(PAYMENTS)).requireChangeBy(PAYMENTS, api);

      ApiOwnedByAnotherTeam refusal = assertThrows(ApiOwnedByAnotherTeam.class,
            () -> ApiOwner.of(List.of(PAYMENTS)).requireChangeBy(ORDERS, api));
      assertEquals(List.of(api, ApiOwner.of(List.of(PAYMENTS))), List.of(refusal.api(), refusal.owner()));
   }

   @Test
   void aRepositoryRefusesTheChangesOfATeamItDoesNotAdmit() {
      ApiOwner.common().requireChangeBy(ORDERS, ORDER_API);
      ApiOwner.of(List.of(ORDERS)).requireChangeBy(ORDERS, ORDER_API);

      RepositoryOwnedByAnotherTeam refusal = assertThrows(RepositoryOwnedByAnotherTeam.class,
            () -> ApiOwner.of(List.of(ORDERS)).requireChangeBy(PAYMENTS, ORDER_API));
      assertEquals(List.of(ORDER_API, ApiOwner.of(List.of(ORDERS))), List.of(refusal.repository(), refusal.owner()));
   }

   // GitHub names owners and repositories regardless of case: a binding or an
   // importer written in another case names the same repository
   @Test
   void onGitHubTheCaseOfABindingOrARepositoryNeverChangesItsOwner() {
      RepositoryOwners owners = new RepositoryOwners(
            List.of(binding(ORDERS, "Payments/Order-API"), binding(PAYMENTS, "PAYMENTS/*")));

      assertEquals(ApiOwner.of(List.of(ORDERS)),
            owners.ownerOf(new RepositoryName(Forge.GITHUB, "payments/ORDER-api")));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)), owners.ownerOf(new RepositoryName(Forge.GITHUB, "Payments/Claims")));
      assertEquals("payments/order-api", new RepositoryName(Forge.GITHUB, "Payments/Order-API").value());
      assertEquals("Org/Project/Repo", new RepositoryName(Forge.AZURE_DEVOPS, "Org/Project/Repo").value());
   }

   // Azure DevOps names organizations, projects and repositories regardless of
   // case too: the owner never depends on it, and the name keeps its case
   @Test
   void onAzureDevOpsTheCaseOfABindingOrARepositoryNeverChangesItsOwner() {
      RepositoryOwners owners = new RepositoryOwners(List.of(azureDevOps(ORDERS, "Contoso/Payments/Order-API"),
            azureDevOps(PAYMENTS, "CONTOSO/payments/*"), azureDevOps(SHARED, "contoso/*")));

      assertEquals(ApiOwner.of(List.of(ORDERS)),
            owners.ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "contoso/PAYMENTS/order-api")));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)),
            owners.ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "Contoso/Payments/claims-api")));
      assertEquals(ApiOwner.of(List.of(SHARED)),
            owners.ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "ContoSo/Shipping/shipping-api")));
      assertEquals(ApiOwner.common(),
            owners.ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "fabrikam/Payments/order-api")));
   }

   // A binding covers the repositories of its own forge only, whatever their
   // segments: payments/order-api/order-api on Azure DevOps is no GitHub
   // repository of payments, nor payments/order-api on GitHub one of Azure
   // DevOps
   @Test
   void aBindingNeverCoversARepositoryOfAnotherForge() {
      RepositoryOwners owners = new RepositoryOwners(
            List.of(binding(PAYMENTS, "payments/*"), azureDevOps(ORDERS, "payments/order-api/*")));

      assertEquals(ApiOwner.of(List.of(ORDERS)),
            owners.ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "payments/order-api/order-api")));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)), owners.ownerOf(ORDER_API));
      assertEquals(ApiOwner.common(), new RepositoryOwners(List.of(binding(PAYMENTS, "payments/*")))
            .ownerOf(new RepositoryName(Forge.AZURE_DEVOPS, "payments/order-api/order-api")));
   }

   @Test
   void aRepositoryBoundToOneTeamIsThatTeamsAloneNeverACommonOrSharedOne() {
      assertTrue(ApiOwner.of(List.of(PAYMENTS)).isSolely(PAYMENTS));
      assertFalse(ApiOwner.of(List.of(PAYMENTS)).isSolely(ORDERS));
      assertFalse(ApiOwner.of(List.of(PAYMENTS, ORDERS)).isSolely(PAYMENTS));
      assertFalse(ApiOwner.common().isSolely(PAYMENTS));
   }

   private static TeamBinding azureDevOps(TeamSpaceId team, String pattern) {
      return new TeamBinding(team, new RepositoryScope(Forge.AZURE_DEVOPS, pattern));
   }

   private static TeamBinding binding(TeamSpaceId team, String pattern) {
      return new TeamBinding(team, new RepositoryScope(Forge.GITHUB, pattern));
   }
}
