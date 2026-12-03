package io.github.qa.foundry.infrastructure.teamspace;

import static org.junit.jupiter.api.Assertions.assertEquals;
import io.github.qa.foundry.domain.shared.ApiOwner;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryLocationInvalid;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

class ConfiguredTeamBindingsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @Test
   void eachTeamSpaceReachesOnlyTheOwnersAndRepositoriesBoundToIt() {
      ConfiguredTeamBindings bindings = new ConfiguredTeamBindings(List.of("payments-team=payments/*",
            " claims-team = claims/claims-api ", "", "payments-team=shared/catalog"));

      assertTrue(bindings.repositoriesOf(PAYMENTS).covers(github("payments/order-api")));
      assertTrue(bindings.repositoriesOf(PAYMENTS).covers(github("shared/catalog")));
      assertFalse(bindings.repositoriesOf(PAYMENTS).covers(github("claims/claims-api")));
      assertTrue(bindings.repositoriesOf(CLAIMS).covers(github("claims/claims-api")));
      assertFalse(bindings.repositoriesOf(CLAIMS).covers(github("claims/other")));
   }

   @Test
   void eachRepositoryBelongsToTheTeamOfItsNarrowestBinding() {
      ConfiguredTeamBindings bindings = new ConfiguredTeamBindings(
            List.of("payments-team=payments/*", "claims-team=payments/claims-api"));

      assertEquals(ApiOwner.of(List.of(PAYMENTS)), bindings.owners().ownerOf(github("payments/order-api")));
      assertEquals(ApiOwner.of(List.of(CLAIMS)), bindings.owners().ownerOf(github("payments/claims-api")));
      assertEquals(ApiOwner.common(), bindings.owners().ownerOf(github("billing/invoice-api")));
   }

   @Test
   void aTeamSpaceWithoutEntryReachesNothing() {
      assertFalse(new ConfiguredTeamBindings(List.of()).repositoriesOf(PAYMENTS).covers(github("payments/order-api")));
      assertFalse(new ConfiguredTeamBindings(List.of("claims-team=claims/*")).repositoriesOf(PAYMENTS)
            .covers(github("claims/claims-api")));
   }

   @ParameterizedTest
   @ValueSource(strings = {"payments/*", "=payments/*"})
   void anEntryWithoutTeamSpaceStopsTheStart(String entry) {
      assertThrows(IllegalArgumentException.class, () -> new ConfiguredTeamBindings(List.of(entry)));
   }

   @ParameterizedTest
   @ValueSource(strings = {"payments-team=*", "payments-team=../*", "payments-team=",
         "payments-team=payments/order-api/extra", "payments-team=payments"})
   void anEntryWhoseScopeIsNotAGitHubScopeStopsTheStartNamingItsSetting(String entry) {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new ConfiguredTeamBindings(List.of(entry)));

      assertTrue(refusal.getMessage().startsWith("foundry.github.team-bindings"), refusal.getMessage());
      assertInstanceOf(RepositoryLocationInvalid.class, refusal.getCause());
   }

   // The administrator binds Azure DevOps repositories apart
   // (foundry.azure-devops.team-bindings): an organization, a project or one
   // repository, never a GitHub one with the same segments
   @Test
   void theAzureDevOpsBindingsNameAzureDevOpsRepositoriesOnly() {
      ConfiguredTeamBindings bindings = new ConfiguredTeamBindings(List.of("payments-team=payments/*"),
            List.of("claims-team=contoso/*", " payments-team = Contoso/Payments/order-api "));

      assertEquals(ApiOwner.of(List.of(CLAIMS)), bindings.owners().ownerOf(azureDevOps("contoso/Claims/claims-api")));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)),
            bindings.owners().ownerOf(azureDevOps("contoso/payments/ORDER-API")));
      assertEquals(ApiOwner.of(List.of(PAYMENTS)), bindings.owners().ownerOf(github("payments/order-api")));
      assertEquals(ApiOwner.common(), bindings.owners().ownerOf(azureDevOps("payments/order-api/order-api")));
      assertTrue(bindings.repositoriesOf(CLAIMS).covers(azureDevOps("contoso/Claims/claims-api")));
      assertFalse(bindings.repositoriesOf(CLAIMS).covers(github("contoso/claims-api")));
   }

   @Test
   void aMalformedAzureDevOpsEntryStopsTheStartNamingItsSetting() {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new ConfiguredTeamBindings(List.of(), List.of("contoso/*")));

      assertTrue(refusal.getMessage().startsWith("foundry.azure-devops.team-bindings"), refusal.getMessage());
   }

   @ParameterizedTest
   @ValueSource(strings = {"claims-team=contoso/../*", "claims-team=contoso/Claims", "claims-team=contoso",
         "claims-team=contoso/Claims/claims-api/*"})
   void anEntryWhoseScopeIsNotAnAzureDevOpsScopeStopsTheStartNamingItsSetting(String entry) {
      IllegalArgumentException refusal = assertThrows(IllegalArgumentException.class,
            () -> new ConfiguredTeamBindings(List.of(), List.of(entry)));

      assertTrue(refusal.getMessage().startsWith("foundry.azure-devops.team-bindings"), refusal.getMessage());
      assertInstanceOf(RepositoryLocationInvalid.class, refusal.getCause());
   }

   private static RepositoryName azureDevOps(String repository) {
      return new RepositoryName(Forge.AZURE_DEVOPS, repository);
   }

   private static RepositoryName github(String repository) {
      return new RepositoryName(Forge.GITHUB, repository);
   }
}
