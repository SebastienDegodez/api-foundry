package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.net.URI;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

class TeamSetupTest {
   private static final ContractSource CONTRACTS = new ContractSource(
         new RepositoryName(Forge.GITHUB, "payments/order-api"), new ContractFilePattern("**/openapi.yaml"));

   @Test
   void pullRequestsNeedTheGitHubAppAndZipDoesNot() {
      assertEquals(DeliveryChannel.PULL_REQUESTS, DeliveryChannel.named("pull-requests"));
      assertEquals(DeliveryChannel.ZIP, DeliveryChannel.named("zip"));
      assertTrue(setup(DeliveryChannel.PULL_REQUESTS, Optional.empty()).requiresGitHubApp());
      assertFalse(setup(DeliveryChannel.ZIP, Optional.empty()).requiresGitHubApp());
      assertEquals("pull-requests", DeliveryChannel.PULL_REQUESTS.identifier());
      assertEquals("zip", DeliveryChannel.ZIP.identifier());
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"email", "ZIP"})
   void anotherDeliveryIsRefused(String delivery) {
      assertEquals(String.valueOf(delivery),
            assertThrows(DeliveryChannelNotSupported.class, () -> DeliveryChannel.named(delivery)).value());
   }

   @Test
   void aSpaceWithoutMicrocksLinkWorksWithoutMicrocks() {
      MicrocksLink link = MicrocksLink.of("https://microcks.preprod.local", "foundry-reader");
      assertTrue(setup(DeliveryChannel.ZIP, Optional.empty()).withoutMicrocks());
      assertFalse(setup(DeliveryChannel.ZIP, Optional.of(link)).withoutMicrocks());
      assertEquals(URI.create("https://microcks.preprod.local"), link.address());
      assertEquals("foundry-reader", link.account().name());
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"ftp://microcks.preprod.local", "microcks.preprod.local", "https:///no-host",
         "http://bad host"})
   void microcksNeedsAnAbsoluteHttpAddress(String address) {
      assertThrows(MicrocksAddressInvalid.class, () -> MicrocksLink.of(address, "foundry-reader"));
   }

   @ParameterizedTest
   @NullAndEmptySource
   @ValueSource(strings = {"  "})
   void microcksNeedsAServiceAccount(String account) {
      assertThrows(MicrocksAddressInvalid.class, () -> MicrocksLink.of("http://microcks:8080", account));
   }

   @Test
   void onlyASpaceConfiguredInItsRepositoryRefusesAFirstLaunch() {
      assertTrue(SetupState.FIRST_LAUNCH.firstLaunch());
      assertFalse(SetupState.SET_UP.firstLaunch());
      assertFalse(SetupState.CONFIGURED_IN_REPOSITORY.firstLaunch());
      assertDoesNotThrow(SetupState.FIRST_LAUNCH::requireSetupAllowed);
      assertDoesNotThrow(SetupState.SET_UP::requireSetupAllowed);
      assertThrows(TeamSpaceConfiguredInRepository.class, SetupState.CONFIGURED_IN_REPOSITORY::requireSetupAllowed);
   }

   private static TeamSetup setup(DeliveryChannel channel, Optional<MicrocksLink> microcks) {
      return new TeamSetup(CONTRACTS, new DeliveryPlan(channel, microcks));
   }
}
