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
import io.github.qa.foundry.application.design.port.RepositoryFiles;
import io.github.qa.foundry.application.design.query.FoundContracts;
import io.github.qa.foundry.application.teamcontext.port.SetupJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetup;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.RepositoryNotReached;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The first launch beyond its scenarios (E5.6, §11 Isolation, §11 Audit): a
 * space configured in its repository is refused, Microcks recorded is shown,
 * each run is journaled, and only a repository an administrator bound to the
 * team space is counted or chosen; any other is refused as unknown, whatever
 * the state of the first launch.
 */
class SetUpTeamSpaceTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final RepositoryName CLAIMS_API = new RepositoryName(Forge.GITHUB, "claims/claims-api");
   private static final SetupAuthor NADIA = new SetupAuthor("nadia");
   private static final TeamBindings PAYMENTS_OWNER = teamSpace -> PAYMENTS.equals(teamSpace)
         ? new BoundRepositories(List.of(new RepositoryScope(Forge.GITHUB, "payments/*")))
         : BoundRepositories.none();

   @Test
   void aSpaceConfiguredInItsRepositoryIsRefusedAndNothingIsRecorded() {
      Setups setups = new Setups(SetupState.CONFIGURED_IN_REPOSITORY);
      Journal journal = new Journal();
      SetUpTeamSpaceHandler handler = new SetUpTeamSpaceHandler(setups, PAYMENTS_OWNER, journal);

      assertThrows(TeamSpaceConfiguredInRepository.class,
            () -> handler.handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(ORDER_API, Optional.empty()))));
      assertTrue(setups.recorded.isEmpty());
      assertTrue(journal.entries.isEmpty());
   }

   @Test
   void aSpaceSetUpByAFirstLaunchRunsItAgainAndShowsMicrocksRecorded() {
      Setups setups = new Setups(SetupState.SET_UP);
      Journal journal = new Journal();
      MicrocksLink link = MicrocksLink.of("https://microcks.preprod.local", "foundry-reader");

      SetupOverview overview = new SetUpTeamSpaceHandler(setups, PAYMENTS_OWNER, journal)
            .handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(ORDER_API, Optional.of(link))));

      assertEquals(List.of(setup(ORDER_API, Optional.of(link))), setups.recorded);
      assertEquals(List.of("payments-team nadia payments/order-api"), journal.entries);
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
   void aRepositoryOutsideTheBindingIsRefusedAtTheFirstLaunchAndNothingIsRecordedNorJournaled() {
      Setups setups = new Setups(SetupState.FIRST_LAUNCH);
      Journal journal = new Journal();
      SetUpTeamSpaceHandler handler = new SetUpTeamSpaceHandler(setups, PAYMENTS_OWNER, journal);

      RepositoryNotReached refusal = assertThrows(RepositoryNotReached.class,
            () -> handler.handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(CLAIMS_API, Optional.empty()))));

      assertEquals(CLAIMS_API, refusal.repository());
      assertTrue(setups.recorded.isEmpty());
      assertTrue(journal.entries.isEmpty());
   }

   @Test
   void aRunIsJournaledBeforeItIsWrittenAndAJournalThatFailsStopsIt() {
      Setups setups = new Setups(SetupState.FIRST_LAUNCH);
      SetUpTeamSpaceHandler failing = new SetUpTeamSpaceHandler(setups, PAYMENTS_OWNER, (teamSpace, author, setup) -> {
         throw new IllegalStateException("journal unwritable");
      });

      assertThrows(IllegalStateException.class,
            () -> failing.handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(ORDER_API, Optional.empty()))));
      assertTrue(setups.recorded.isEmpty(), "no setup is written without its journal line");

      Journal journal = new Journal();
      SetUpTeamSpaceHandler handler = new SetUpTeamSpaceHandler(new Setups(SetupState.FIRST_LAUNCH) {
         @Override
         public void record(TeamSpaceId teamSpaceId, TeamSetup setup) {
            assertEquals(1, journal.entries.size(), "journaled first");
            super.record(teamSpaceId, setup);
         }
      }, PAYMENTS_OWNER, journal);
      handler.handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(ORDER_API, Optional.empty())));
      assertEquals(1, journal.entries.size());
   }

   @Test
   void aTeamSpaceBoundToNothingChoosesNoRepository() {
      SetUpTeamSpaceHandler handler = new SetUpTeamSpaceHandler(new Setups(SetupState.FIRST_LAUNCH),
            teamSpace -> BoundRepositories.none(), new Journal());

      assertThrows(RepositoryNotReached.class,
            () -> handler.handle(new SetUpTeamSpace(PAYMENTS, NADIA, setup(ORDER_API, Optional.empty()))));
   }

   @Test
   void theContractsOfABoundRepositoryAreCountedAndTheTruncationReported() {
      FindRepositoryContractsHandler finder = new FindRepositoryContractsHandler(
            branch -> Optional.of(new RepositoryFiles(List.of("openapi.yaml", "README.md"), true)),
            new RepositoryDeclaration(PAYMENTS_OWNER));

      FoundContracts found = finder.handle(find(ORDER_API));

      assertEquals(1, found.count());
      assertEquals(List.of("openapi.yaml"), found.paths());
      assertTrue(found.truncated());
   }

   @Test
   void aRepositoryOutsideTheBindingIsRefusedAsUnknownEvenAtTheFirstLaunch() {
      List<RepositoryBranch> asked = new ArrayList<>();
      FindRepositoryContractsHandler finder = new FindRepositoryContractsHandler(branch -> {
         asked.add(branch);
         return Optional.of(new RepositoryFiles(List.of("openapi.yaml"), false));
      }, new RepositoryDeclaration(PAYMENTS_OWNER));

      RepositoryNotReached refusal = assertThrows(RepositoryNotReached.class, () -> finder.handle(find(CLAIMS_API)));

      assertEquals(CLAIMS_API, refusal.repository());
      assertTrue(asked.isEmpty(), "the forge is never asked about another team's repository");
   }

   @Test
   void aBoundRepositoryTheForgeDoesNotReachIsRefusedTheSameWay() {
      FindRepositoryContractsHandler finder = new FindRepositoryContractsHandler(branch -> Optional.empty(),
            new RepositoryDeclaration(PAYMENTS_OWNER));

      assertEquals(ORDER_API,
            assertThrows(RepositoryNotReached.class, () -> finder.handle(find(ORDER_API))).repository());
   }

   private static FindRepositoryContracts find(RepositoryName repository) {
      return new FindRepositoryContracts(PAYMENTS, new RepositoryBranch(repository, new BranchName("main")),
            new ContractFilePattern("**/openapi.yaml"));
   }

   private static TeamSetup setup(RepositoryName repository, Optional<MicrocksLink> microcks) {
      return new TeamSetup(new ContractSource(repository, new ContractFilePattern("**/openapi.yaml")),
            new DeliveryPlan(DeliveryChannel.PULL_REQUESTS, microcks));
   }

   private static final class Journal implements SetupJournal {
      private final List<String> entries = new ArrayList<>();

      @Override
      public void record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) {
         entries.add(teamSpaceId.value() + " " + author.name() + " " + setup.contracts().repository().value());
      }
   }

   private static class Setups implements TeamSetups {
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
