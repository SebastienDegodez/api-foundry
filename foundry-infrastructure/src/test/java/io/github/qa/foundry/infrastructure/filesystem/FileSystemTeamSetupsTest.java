package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.SetupState;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TeamSpaceConfiguredInRepository;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

class FileSystemTeamSetupsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");

   @TempDir
   Path directory;

   @Test
   void aSpaceWithoutConfigurationIsAtItsFirstLaunch() {
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      assertEquals(SetupState.FIRST_LAUNCH, setups.state(PAYMENTS));
      assertEquals(Optional.empty(), setups.setup(PAYMENTS));
   }

   @Test
   void aConfigurationWrittenByHandIsNotAFirstLaunch() throws IOException {
      write("config.yaml", "seed: 4211\n");

      assertEquals(SetupState.CONFIGURED_IN_REPOSITORY, new FileSystemTeamSetups(directory).state(PAYMENTS));
      assertEquals(Optional.empty(), new FileSystemTeamSetups(directory).setup(PAYMENTS));
   }

   @Test
   void theFirstLaunchIsRecordedWithTheRepositoryAllowedAndASeedAndReadBack() {
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);
      TeamSetup chosen = setup(DeliveryChannel.PULL_REQUESTS,
            Optional.of(MicrocksLink.of("https://microcks.preprod.local", "foundry-reader")));

      setups.record(PAYMENTS, chosen);

      assertEquals(SetupState.SET_UP, setups.state(PAYMENTS));
      assertEquals(Optional.of(chosen), setups.setup(PAYMENTS));
      FileSystemTeamFolder folder = new FileSystemTeamFolder(directory);
      assertTrue(folder.repositories(PAYMENTS).allows(ORDER_API));
      assertEquals(Optional.of(new Seed("payments-team")), folder.configuration(PAYMENTS).seed());
      assertFalse(Files.exists(foundry().resolve("mappings.yaml")));
   }

   @Test
   void aSecondLaunchKeepsTheSeedOtherKeysAndRepositoriesWithoutDuplicates() throws IOException {
      write("config.yaml", "seed: 4211\nprLanguage: fr\nrepositories:\n  github: [payments/order-api, payments/old]\n"
            + "setup:\n  delivery: zip\n");
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()));

      String configuration = Files.readString(foundry().resolve("config.yaml"));
      assertTrue(configuration.contains("seed: 4211"), configuration);
      assertTrue(configuration.contains("prLanguage: fr"), configuration);
      assertEquals(1, configuration.split("payments/order-api", -1).length - 2, configuration);
      assertTrue(configuration.contains("payments/old"), configuration);
      assertTrue(configuration.contains("microcks: skipped"), configuration);
      assertTrue(configuration.contains("ai: none"), configuration);
      assertEquals(Optional.of(setup(DeliveryChannel.ZIP, Optional.empty())), setups.setup(PAYMENTS));
   }

   @Test
   void microcksSkippedWritesTheTrafficMappingsOnlyWhenThereAreNone() throws IOException {
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()));
      assertTrue(Files.readString(foundry().resolve("mappings.yaml")).contains("traffic: []"));

      write("mappings.yaml", "gherkin: {}\n");
      setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()));
      assertEquals("gherkin: {}\n", Files.readString(foundry().resolve("mappings.yaml")));
   }

   @Test
   void aNewRunReplacesTheRepositoryOfThePreviousOneInsteadOfAddingIt() {
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);
      RepositoryName refunds = new RepositoryName(Forge.GITHUB, "payments/refunds");

      setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()));
      setups.record(PAYMENTS, setup(refunds, DeliveryChannel.ZIP, Optional.empty()));

      FileSystemTeamFolder folder = new FileSystemTeamFolder(directory);
      assertTrue(folder.repositories(PAYMENTS).allows(refunds));
      assertFalse(folder.repositories(PAYMENTS).allows(ORDER_API));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "seed: [4211\n", "- a list\n", "just text\n"})
   void aPresentButUnreadableConfigurationIsConfiguredInTheRepositoryAndNeverOverwritten(String text)
         throws IOException {
      write("config.yaml", text);
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      assertEquals(SetupState.CONFIGURED_IN_REPOSITORY, setups.state(PAYMENTS));
      assertEquals(Optional.empty(), setups.setup(PAYMENTS));
      assertThrows(TeamSpaceConfiguredInRepository.class,
            () -> setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty())));
      assertEquals(text, Files.readString(foundry().resolve("config.yaml")));
      assertFalse(Files.exists(foundry().resolve("mappings.yaml")));
   }

   @Test
   void aSetupEditedIntoSomethingUnreadableIsStillSetUpButShowsNoChoice() throws IOException {
      write("config.yaml", "setup:\n  contracts: {forge: svn}\n  delivery: zip\n");
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      assertEquals(SetupState.SET_UP, setups.state(PAYMENTS));
      assertEquals(Optional.empty(), setups.setup(PAYMENTS));
   }

   @Test
   void aFoundryFolderLinkedElsewhereIsNeverReadNorWritten() throws IOException {
      Path elsewhere = Files.createDirectories(directory.resolve("claims-team").resolve(".foundry"));
      Files.writeString(elsewhere.resolve("config.yaml"), "seed: 1\n");
      Files.createDirectories(directory.resolve("payments-team"));
      Files.createSymbolicLink(foundry(), elsewhere);
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      assertEquals(SetupState.CONFIGURED_IN_REPOSITORY, setups.state(PAYMENTS));
      assertThrows(TeamSpaceConfiguredInRepository.class,
            () -> setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty())));
      assertEquals("seed: 1\n", Files.readString(elsewhere.resolve("config.yaml")));
      assertFalse(Files.exists(elsewhere.resolve("mappings.yaml")));
   }

   @Test
   void aConfigurationLinkedElsewhereIsNeverReadNorWritten() throws IOException {
      Path elsewhere = Files.writeString(directory.resolve("other.yaml"), "seed: 1\nsetup: {}\n");
      Files.createDirectories(foundry());
      Files.createSymbolicLink(foundry().resolve("config.yaml"), elsewhere);
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);

      assertEquals(SetupState.CONFIGURED_IN_REPOSITORY, setups.state(PAYMENTS));
      assertEquals(Optional.empty(), setups.setup(PAYMENTS));
      assertThrows(TeamSpaceConfiguredInRepository.class,
            () -> setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty())));
      assertEquals("seed: 1\nsetup: {}\n", Files.readString(elsewhere));
   }

   @Test
   void aMappingsFileLinkedElsewhereIsLeftAlone() throws IOException {
      Path elsewhere = Files.writeString(directory.resolve("other.yaml"), "kept\n");
      Files.createDirectories(foundry());
      Files.createSymbolicLink(foundry().resolve("mappings.yaml"), elsewhere);

      new FileSystemTeamSetups(directory).record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()));

      assertEquals("kept\n", Files.readString(elsewhere));
   }

   @Test
   void concurrentRunsOfOneTeamSpaceLeaveOneWholeConfigurationAndNoTemporaryFile() throws Exception {
      FileSystemTeamSetups setups = new FileSystemTeamSetups(directory);
      ExecutorService runs = Executors.newFixedThreadPool(8);
      try {
         List<Future<?>> done = IntStream.range(0, 32)
               .<Future<?>>mapToObj(
                     run -> runs.submit(() -> setups.record(PAYMENTS, setup(DeliveryChannel.ZIP, Optional.empty()))))
               .toList();
         for (Future<?> run : done) {
            run.get();
         }
      } finally {
         runs.shutdownNow();
      }

      assertEquals(Optional.of(setup(DeliveryChannel.ZIP, Optional.empty())), setups.setup(PAYMENTS));
      try (Stream<Path> files = Files.list(foundry())) {
         assertEquals(List.of("config.yaml", "mappings.yaml"),
               files.map(file -> file.getFileName().toString()).sorted().toList());
      }
   }

   private static TeamSetup setup(DeliveryChannel channel, Optional<MicrocksLink> microcks) {
      return setup(ORDER_API, channel, microcks);
   }

   private static TeamSetup setup(RepositoryName repository, DeliveryChannel channel, Optional<MicrocksLink> microcks) {
      return new TeamSetup(new ContractSource(repository, new ContractFilePattern("**/openapi.{yaml,json}")),
            new DeliveryPlan(channel, microcks));
   }

   private Path foundry() {
      return directory.resolve("payments-team").resolve(".foundry");
   }

   private void write(String file, String text) throws IOException {
      Files.createDirectories(foundry());
      Files.writeString(foundry().resolve(file), text);
   }
}
