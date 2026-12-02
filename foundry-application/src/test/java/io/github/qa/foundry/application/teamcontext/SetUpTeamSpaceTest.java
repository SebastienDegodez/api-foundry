package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.query.FindRepositoryContracts;
import io.github.qa.foundry.application.design.query.FindRepositoryContractsHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpace;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpaceHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetup;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The first launch beyond its scenarios (E5.6, §11 Isolation): a space
 * configured in its repository is refused, Microcks connected is shown, and a
 * repository is readable only while it is allowed or the space is at its first
 * launch.
 */
class SetUpTeamSpaceTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName CLAIMS_API = new RepositoryName(Forge.GITHUB, "claims/claims-api");

   @Test
   void aSpaceConfiguredInItsRepositoryIsRefusedAndNothingIsRecorded() {
      Setups setups = new Setups(SetupState.CONFIGURED_IN_REPOSITORY);
      SetUpTeamSpaceHandler handler = new SetUpTeamSpaceHandler(setups);

      assertThrows(TeamSpaceConfiguredInRepository.class,
            () -> handler.handle(new SetUpTeamSpace(PAYMENTS, setup(Optional.empty()))));
      assertTrue(setups.recorded.isEmpty());
   }

   @Test
   void aSpaceSetUpByAFirstLaunchRunsItAgainAndShowsMicrocksConnected() {
      Setups setups = new Setups(SetupState.SET_UP);
      MicrocksLink link = MicrocksLink.of("https://microcks.preprod.local", "foundry-reader");

      SetupOverview overview = new SetUpTeamSpaceHandler(setups)
            .handle(new SetUpTeamSpace(PAYMENTS, setup(Optional.of(link))));

      assertEquals(List.of(setup(Optional.of(link))), setups.recorded);
      assertEquals("payments-team", overview.teamSpace());
      assertFalse(overview.firstLaunch());
      assertEquals("https://microcks.preprod.local", overview.microcksUrl());
      assertFalse(overview.withoutMicrocks());
      assertTrue(overview.gitHubAppRequired());
      assertEquals("none", overview.ai());
   }

   @Test
   void aSpaceAtItsFirstLaunchShowsNoChoiceYet() {
      SetupOverview overview = new RetrieveTeamSetupHandler(new Setups(SetupState.FIRST_LAUNCH))
            .handle(new RetrieveTeamSetup(PAYMENTS));

      assertTrue(overview.firstLaunch());
      assertNull(overview.repository());
      assertNull(overview.delivery());
      assertNull(overview.microcksUrl());
      assertFalse(overview.withoutMicrocks());
      assertFalse(overview.gitHubAppRequired());
      assertEquals("none", overview.ai());
   }

   @Test
   void aRepositoryIsReadOnlyWhenAllowedOrAtTheFirstLaunch() {
      FindRepositoryContractsHandler setUp = finder(SetupState.SET_UP);
      FindRepositoryContractsHandler atFirstLaunch = finder(SetupState.FIRST_LAUNCH);

      assertEquals(1, setUp.handle(find(ORDER_API)).count());
      assertEquals(0, setUp.handle(find(CLAIMS_API)).count());
      assertEquals(List.of(), setUp.handle(find(CLAIMS_API)).paths());
      assertEquals(1, atFirstLaunch.handle(find(CLAIMS_API)).count());
   }

   private static FindRepositoryContractsHandler finder(SetupState state) {
      return new FindRepositoryContractsHandler(branch -> List.of("openapi.yaml", "README.md"),
            new RepositoryDeclaration(teamSpace -> new AllowedRepositories(List.of(ORDER_API)), new Setups(state)));
   }

   private static FindRepositoryContracts find(RepositoryName repository) {
      return new FindRepositoryContracts(PAYMENTS, new RepositoryBranch(repository, new BranchName("main")),
            new ContractFilePattern("**/openapi.yaml"));
   }

   private static TeamSetup setup(Optional<MicrocksLink> microcks) {
      return new TeamSetup(new ContractSource(ORDER_API, new ContractFilePattern("**/openapi.yaml")),
            new DeliveryPlan(DeliveryChannel.PULL_REQUESTS, microcks));
   }

   private static final class Setups implements TeamSetups {
      private final SetupState state;
      private final List<TeamSetup> recorded = new ArrayList<>();

      Setups(SetupState state) {
         this.state = state;
      }

      @Override
      public SetupState state(TeamSpaceId teamSpaceId) {
         return state;
      }

      @Override
      public Optional<TeamSetup> setup(TeamSpaceId teamSpaceId) {
         return Optional.empty();
      }

      @Override
      public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
         recorded.add(setup);
      }
   }
}
