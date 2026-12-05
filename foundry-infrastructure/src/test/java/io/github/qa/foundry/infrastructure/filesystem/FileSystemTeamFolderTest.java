package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import io.github.qa.foundry.domain.teamcontext.MemoryFileNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.logging.Logger;
import java.util.logging.LogRecord;
import java.util.logging.Handler;
import java.util.ArrayList;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The team folders of an instance, read from disk (teamcontext.md § Gateway).
 */
class FileSystemTeamFolderTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @TempDir
   Path directory;

   @Test
   void allowsTheRepositoriesItsConfigurationNamesByForge() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 4211\nrepositories:\n  github:\n    - payments/order-api\n"
            + "    - payments/../secrets\n    - acme/payments/order-api\n    - 42\n  gitlab:\n    - payments/claims\n");

      AllowedRepositories allowed = folder().repositories(PAYMENTS);

      assertTrue(allowed.allows(new RepositoryName(Forge.GITHUB, "payments/order-api")));
      assertFalse(allowed.allows(new RepositoryName(Forge.GITHUB, "payments/claims")));
   }

   @Test
   void allowsTheAzureDevOpsRepositoriesItsConfigurationNamesOnAzureDevOpsOnly() throws IOException {
      write(PAYMENTS, "config.yaml", "repositories:\n  azure-devops:\n    - contoso/Payments/order-api\n"
            + "    - Payments/order-api\n  github:\n    - payments/order-api\n");

      AllowedRepositories allowed = folder().repositories(PAYMENTS);

      assertTrue(allowed.allows(new RepositoryName(Forge.AZURE_DEVOPS, "contoso/Payments/order-api")));
      assertFalse(allowed.allows(new RepositoryName(Forge.GITHUB, "contoso/order-api")));
      assertTrue(allowed.allows(new RepositoryName(Forge.GITHUB, "payments/order-api")));
      // GitHub names repositories regardless of case (API ownership rule)
      assertTrue(allowed.allows(new RepositoryName(Forge.GITHUB, "Payments/Order-API")));
   }

   @Test
   void allowsNoRepositoryUnlessItsConfigurationNamesOne() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 4211\n");
      write(CLAIMS, "config.yaml", "");

      RepositoryName orderApi = new RepositoryName(Forge.GITHUB, "payments/order-api");
      assertFalse(folder().repositories(PAYMENTS).allows(orderApi));
      assertFalse(folder().repositories(CLAIMS).allows(orderApi));
      assertFalse(folder().repositories(new TeamSpaceId("absent-team")).allows(orderApi));
   }

   @Test
   void readsTheAiProviderItsConfigurationNames() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 4211\nai: copilot-cli\n");

      assertEquals(Optional.of(new AiProvider("copilot-cli")), folder().aiProviderOf(PAYMENTS));
   }

   @ParameterizedTest
   @ValueSource(strings = {"seed: 4211\n", "ai: none\n", "ai: Copilot CLI; rm -rf\n", "ai:\n  - copilot-cli\n", ""})
   void allowsNoAiUnlessItsConfigurationNamesAProvider(String configuration) throws IOException {
      write(PAYMENTS, "config.yaml", configuration);

      assertEquals(Optional.empty(), folder().aiProviderOf(PAYMENTS));
      assertEquals(Optional.empty(), folder().aiProviderOf(new TeamSpaceId("absent-team")));
   }

   @Test
   void readsTheSeedAndThePrLanguageOfConfigYaml() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 4211\nprLanguage: fr\n");

      assertEquals(new TeamConfiguration(Optional.of(new Seed("4211")), new PrLanguage("fr")),
            folder().configuration(PAYMENTS));
   }

   @Test
   void aConfigurationWithoutSeedOrLanguageHasNoSeedAndTheDefaultLanguage() throws IOException {
      write(PAYMENTS, "config.yaml", "mode: report\nseed: ''\n");

      assertEquals(new TeamConfiguration(Optional.empty(), new PrLanguage("en")), folder().configuration(PAYMENTS));
   }

   @ParameterizedTest
   @ValueSource(strings = {"seed:\n  - 4211\n", ""})
   void aSeedWrittenAsAListOrAnEmptyConfigurationIsNoSeed(String configuration) throws IOException {
      write(PAYMENTS, "config.yaml", configuration);

      assertEquals(Optional.empty(), folder().configuration(PAYMENTS).seed());
   }

   @Test
   void aTeamSpaceWithoutFolderHasNoSeedAndNoDictionary() {
      assertEquals(new TeamConfiguration(Optional.empty(), new PrLanguage("en")), folder().configuration(CLAIMS));
      assertEquals(List.of(), folder().dictionaries(CLAIMS));
   }

   @Test
   void anUnsupportedPrLanguageIsRefused() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 4211\nprLanguage: de\n");

      assertThrows(PrLanguageNotSupported.class, () -> folder().configuration(PAYMENTS));
   }

   @Test
   void listsTheCsvAndYamlDictionariesOfTheTeamSpaceInNameOrder() throws IOException {
      write(PAYMENTS, "dictionaries/iban-fr.csv", "iban\n");
      write(PAYMENTS, "dictionaries/cities.yaml", "- Paris\n");
      write(PAYMENTS, "dictionaries/currencies.yml", "- EUR\n");
      write(PAYMENTS, "dictionaries/README.md", "notes\n");
      write(PAYMENTS, "dictionaries/csv", "no extension\n");
      Files.createDirectories(directory.resolve("payments-team/.foundry/dictionaries/archive.csv"));
      write(CLAIMS, "dictionaries/claims.csv", "claim\n");

      assertEquals(List.of(new DictionaryName("cities.yaml"), new DictionaryName("currencies.yml"),
            new DictionaryName("iban-fr.csv")), folder().dictionaries(PAYMENTS));
   }

   @Test
   void readsACsvDictionaryWhoseHeaderNamesTheFieldAndEachLineAValue() throws IOException {
      write(PAYMENTS, "dictionaries/pastry-names.csv",
            "\uFEFFname\r\nMillefeuille\n\n  Eclair  \n\"Paris-Brest, \"\"le vrai\"\"\"\n");

      assertEquals(List.of(new TeamDictionary(new DictionaryName("pastry-names.csv"), "name",
            List.of("Millefeuille", "Eclair", "Paris-Brest, \"le vrai\""))), folder().readDictionaries(PAYMENTS));
   }

   @Test
   void readsAYamlDictionaryOfOneKeyHoldingAList() throws IOException {
      write(PAYMENTS, "dictionaries/vat-numbers.yaml", "vatNumber:\n  - FR01404833048\n  - 42\n");
      write(PAYMENTS, "dictionaries/prices.yml", "price: [9.90, 4.4]\n");

      assertEquals(List.of(new TeamDictionary(new DictionaryName("prices.yml"), "price", List.of("9.90", "4.4")),
            new TeamDictionary(new DictionaryName("vat-numbers.yaml"), "vatNumber", List.of("FR01404833048", "42"))),
            folder().readDictionaries(PAYMENTS));
   }

   @Test
   void aTeamSpaceWithoutFolderHasNoDictionaryToRead() {
      assertEquals(List.of(), folder().readDictionaries(CLAIMS));
   }

   // AC-02 on disk: a dictionary changed in the repository is read again
   @Test
   void aChangedDictionaryIsReadAgain() throws IOException {
      write(PAYMENTS, "dictionaries/postal-codes-fr.csv", "postalCode\n75011\n");
      FileSystemTeamFolder folder = folder();
      folder.readDictionaries(PAYMENTS);
      write(PAYMENTS, "dictionaries/postal-codes-fr.csv", "postalCode\n75011\n59140\n");

      assertEquals(List.of("75011", "59140"), folder.readDictionaries(PAYMENTS).getFirst().values());
   }

   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"d.csv|name,price\\nEclair,2.5", "d.csv|name\\nEclair,2.5",
         "d.csv|name\\nEc\"lair", "d.csv|name\\n\"Ec\"lair\"", "d.csv|name", "d.csv|' \\n '", "d.yaml|- Paris\\n- Lyon",
         "d.yaml|city: [Paris]\\ncountry: [FR]", "d.yaml|city: Paris", "d.yaml|city:\\n  - {name: Paris}",
         "d.yaml|city: []", "d.yaml|''", "d.yaml|city: [Paris", "d.yaml|city: [&paris Paris, *paris]",
         "d.yaml|city: [~, null]"})
   void aDictionaryOfAnotherShapeIsNotReadable(String file, String content) throws IOException {
      write(PAYMENTS, "dictionaries/" + file, content.replace("\\n", "\n"));

      DictionaryNotReadable refusal = assertThrows(DictionaryNotReadable.class,
            () -> folder().readDictionaries(PAYMENTS));
      assertEquals(new DictionaryName(file), refusal.name());
   }

   @Test
   void theEmptyItemsOfAYamlDictionaryAreSkippedLikeBlankLines() throws IOException {
      write(PAYMENTS, "dictionaries/cities.yaml", "city:\n  - Paris\n  - ~\n  -\n  - null\n  - Lyon\n");

      assertEquals(List.of("Paris", "Lyon"), folder().readDictionaries(PAYMENTS).getFirst().values());
   }

   @Test
   void aDictionaryThatIsNotUtf8TextIsNotReadable() throws IOException {
      Path file = directory.resolve("payments-team/.foundry/dictionaries/cities.csv");
      Files.createDirectories(file.getParent());
      Files.write(file, new byte[]{'c', 'i', 't', 'y', '\n', (byte) 0xC3, (byte) 0x28, '\n'});

      assertEquals(new DictionaryName("cities.csv"),
            assertThrows(DictionaryNotReadable.class, () -> folder().readDictionaries(PAYMENTS)).name());
   }

   // §11 Isolation: a team space never reads another team's dictionary
   @Test
   void aDictionaryLinkedToAnotherTeamsFileIsNotReadable() throws IOException {
      write(CLAIMS, "dictionaries/claims.csv", "claim\nC-1042\n");
      Path link = directory.resolve("payments-team/.foundry/dictionaries/claims.csv");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("claims-team/.foundry/dictionaries/claims.csv"));

      assertEquals(new DictionaryName("claims.csv"),
            assertThrows(DictionaryNotReadable.class, () -> folder().readDictionaries(PAYMENTS)).name());
   }

   @Test
   void aDictionariesFolderLinkedToAnotherTeamsFolderIsNotReadable() throws IOException {
      write(CLAIMS, "dictionaries/claims.csv", "claim\nC-1042\n");
      Path link = directory.resolve("payments-team/.foundry/dictionaries");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("claims-team/.foundry/dictionaries"));

      assertThrows(DictionaryNotReadable.class, () -> folder().readDictionaries(PAYMENTS));
   }

   @Test
   void aDictionaryLinkedToAFileOfItsOwnTeamSpaceIsRead() throws IOException {
      write(PAYMENTS, "shared/cities.csv", "city\nParis\n");
      Path link = directory.resolve("payments-team/.foundry/dictionaries/cities.csv");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("payments-team/.foundry/shared/cities.csv"));

      assertEquals(List.of("Paris"), folder().readDictionaries(PAYMENTS).getFirst().values());
   }

   @Test
   void givesTheTextOfADictionaryAndOfTheConfigurationAsWritten() throws IOException {
      write(PAYMENTS, "dictionaries/pastry-names.csv", "name\nMillefeuille\n\nEclair\n");
      write(PAYMENTS, "config.yaml", "seed: 4211\nconfidenceThreshold: 0.80 # team\n");

      assertEquals(Optional.of("name\nMillefeuille\n\nEclair\n"),
            folder().dictionaryText(PAYMENTS, new DictionaryName("pastry-names.csv")));
      assertEquals(Optional.of("seed: 4211\nconfidenceThreshold: 0.80 # team\n"), folder().configurationText(PAYMENTS));
   }

   @Test
   void aTeamSpaceWithoutConfigurationHasNoConfigurationText() {
      assertEquals(Optional.empty(), folder().configurationText(PAYMENTS));
   }

   @Test
   void aConfigurationLinkedToAnotherTeamsFileIsNeitherReadNorAllowsItsRepositories() throws IOException {
      write(CLAIMS, "config.yaml", "seed: 77\nprLanguage: en\nconfidenceThreshold: 0.95\n"
            + "repositories:\n  github:\n    - claims/claims-api\n");
      Path link = directory.resolve("payments-team/.foundry/config.yaml");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("claims-team/.foundry/config.yaml"));

      assertEquals(Optional.empty(), folder().configurationText(PAYMENTS));
      assertTrue(folder().configurationUnreadable(PAYMENTS));
      assertFalse(folder().configurationUnreadable(CLAIMS));
      assertEquals(List.of(), folder().repositories(PAYMENTS).names());
      assertEquals(Optional.empty(), folder().configuration(PAYMENTS).seed());
      assertEquals(Optional.of(new Seed("77")), folder().configuration(CLAIMS).seed());
   }

   @Test
   void aConfigurationThatIsNotUtf8TextHasNoConfigurationText() throws IOException {
      Path file = directory.resolve("payments-team/.foundry/config.yaml");
      Files.createDirectories(file.getParent());
      Files.write(file, new byte[]{'s', 'e', 'e', 'd', ':', ' ', (byte) 0xC3, (byte) 0x28, '\n'});

      assertEquals(Optional.empty(), folder().configurationText(PAYMENTS));
      assertTrue(folder().configurationUnreadable(PAYMENTS));
   }

   @Test
   void anAbsentConfigurationIsNotUnreadable() {
      assertFalse(folder().configurationUnreadable(PAYMENTS));
   }

   @Test
   void aConfigurationLinkedToAFileOfItsOwnTeamSpaceIsRead() throws IOException {
      write(PAYMENTS, "shared/config.yaml", "seed: 4211\n");
      Path link = directory.resolve("payments-team/.foundry/config.yaml");
      Files.createSymbolicLink(link, directory.resolve("payments-team/.foundry/shared/config.yaml"));

      assertEquals(Optional.of("seed: 4211\n"), folder().configurationText(PAYMENTS));
      assertFalse(folder().configurationUnreadable(PAYMENTS));
      assertEquals(Optional.of(new Seed("4211")), folder().configuration(PAYMENTS).seed());
   }

   @Test
   void givesNoTextForANameThatIsNotOneOfItsDictionaries() throws IOException {
      write(CLAIMS, "dictionaries/claims.csv", "claim\nC-1042\n");
      write(PAYMENTS, "dictionaries/pastry-names.csv", "name\nEclair\n");
      write(PAYMENTS, "notes.txt", "secret\n");

      assertEquals(Optional.empty(), folder().dictionaryText(PAYMENTS, new DictionaryName("claims.csv")));
      assertEquals(Optional.empty(), folder().dictionaryText(PAYMENTS,
            new DictionaryName("../../claims-team/.foundry/dictionaries/claims.csv")));
      assertEquals(Optional.empty(), folder().dictionaryText(PAYMENTS, new DictionaryName("../notes.txt")));
   }

   @Test
   void aDictionaryLinkedToAnotherTeamsFileHasNoTextToEdit() throws IOException {
      write(CLAIMS, "dictionaries/claims.csv", "claim\nC-1042\n");
      Path link = directory.resolve("payments-team/.foundry/dictionaries/claims.csv");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("claims-team/.foundry/dictionaries/claims.csv"));

      assertThrows(DictionaryNotReadable.class,
            () -> folder().dictionaryText(PAYMENTS, new DictionaryName("claims.csv")));
   }

   @Test
   void readsAnEditedCsvOrYamlTextAsAGenerationReadsIt() {
      TeamDictionary csv = folder().readDictionary(new DictionaryName("pastry-names.csv"),
            "name\nMillefeuille\nParis-Brest\n");
      TeamDictionary yaml = folder().readDictionary(new DictionaryName("vat-numbers.yaml"),
            "vatNumber:\n  - FR40303265045\n");

      assertEquals(List.of("Millefeuille", "Paris-Brest"), csv.values());
      assertEquals("vatNumber", yaml.field());
      assertEquals(List.of("FR40303265045"), yaml.values());
   }

   @Test
   void refusesAnEditedTextAGenerationCouldNotRead() {
      assertThrows(DictionaryNotReadable.class,
            () -> folder().readDictionary(new DictionaryName("pastry-names.csv"), "name\nParis, Brest\n"));
      assertThrows(DictionaryNotReadable.class,
            () -> folder().readDictionary(new DictionaryName("vat-numbers.yaml"), "- FR40303265045\n"));
   }

   @Test
   void readsTheBodyAliasesAndTheRetentionOfItsTraffic() throws IOException {
      write(PAYMENTS, "config.yaml", "traffic:\n  bodyAliases:\n    request: [request_body, 42]\n"
            + "    response: [response_body]\n  retentionDays: 3\n");
      write(CLAIMS, "config.yaml", "traffic:\n  retentionDays: soon\n");

      io.github.qa.foundry.domain.traffic.TrafficSettings payments = folder().settingsOf(PAYMENTS);

      assertEquals(List.of("http.request.body.content", "request_body"), payments.bodies().request().names());
      assertEquals(List.of("http.response.body.content", "response_body"), payments.bodies().response().names());
      assertEquals(3, payments.retention().days());
      assertEquals(io.github.qa.foundry.domain.traffic.TrafficSettings.standard(), folder().settingsOf(CLAIMS));
      assertEquals(io.github.qa.foundry.domain.traffic.TrafficSettings.standard(),
            folder().settingsOf(new TeamSpaceId("unknown-team")));
   }

   @Test
   void aRetentionUnderOneDayReadsAsSevenDaysAndOneDayIsKept() throws IOException {
      write(PAYMENTS, "config.yaml", "traffic:\n  retentionDays: 0\n");
      write(CLAIMS, "config.yaml", "traffic:\n  retentionDays: 1\n");

      assertEquals(7, folder().settingsOf(PAYMENTS).retention().days());
      assertEquals(1, folder().settingsOf(CLAIMS).retention().days());
   }

   @Test
   void aRetentionOverThirtyDaysWrittenByHandReadsAsSevenDaysAndThirtyIsKept() throws IOException {
      write(PAYMENTS, "config.yaml", "traffic:\n  retentionDays: 45\n");
      write(CLAIMS, "config.yaml", "traffic:\n  retentionDays: 30\n");

      assertEquals(7, folder().settingsOf(PAYMENTS).retention().days());
      assertEquals(30, folder().settingsOf(CLAIMS).retention().days());
   }

   @Test
   void enabledFalseSwitchesTheReceptionOffAndAnythingElseLeavesItOn() throws IOException {
      write(PAYMENTS, "config.yaml", "traffic:\n  enabled: false\n");
      write(CLAIMS, "config.yaml", "traffic:\n  enabled: \"false\"\n");

      assertEquals(io.github.qa.foundry.domain.traffic.ReceptionSwitch.OFF, folder().receptionOf(PAYMENTS));
      assertEquals(io.github.qa.foundry.domain.traffic.ReceptionSwitch.ON, folder().receptionOf(CLAIMS));
      assertEquals(io.github.qa.foundry.domain.traffic.ReceptionSwitch.ON,
            folder().receptionOf(new TeamSpaceId("unknown-team")));
   }

   @Test
   void enabledTrueOrNoTrafficKeyLeavesTheReceptionOn() throws IOException {
      write(PAYMENTS, "config.yaml", "traffic:\n  enabled: true\n");
      write(CLAIMS, "config.yaml", "seed: 42\n");

      assertEquals(io.github.qa.foundry.domain.traffic.ReceptionSwitch.ON, folder().receptionOf(PAYMENTS));
      assertEquals(io.github.qa.foundry.domain.traffic.ReceptionSwitch.ON, folder().receptionOf(CLAIMS));
   }

   @Test
   void sourcesPrimaryMicrocksDesignatesMicrocksAndAnythingElseTheRepository() throws IOException {
      TeamSpaceId shop = new TeamSpaceId("shop-team");
      write(PAYMENTS, "config.yaml", "sources:\n  primary: microcks\n");
      write(CLAIMS, "config.yaml", "sources:\n  primary: gitlab\n");
      write(shop, "config.yaml", "sources:\n  primary: [microcks]\n");

      assertEquals(List.of(PrimarySource.MICROCKS, PrimarySource.GIT, PrimarySource.GIT, PrimarySource.GIT),
            List.of(folder().primarySource(PAYMENTS), folder().primarySource(CLAIMS), folder().primarySource(shop),
                  folder().primarySource(new TeamSpaceId("unknown-team"))));
   }

   @Test
   void microcksInAnyCaseIsMicrocksAndAnUnknownValueIsWarnedOnceSanitized() throws IOException {
      write(PAYMENTS, "config.yaml", "sources:\n  primary: MicroCKS\n");
      write(CLAIMS, "config.yaml", "sources:\n  primary: \"gitlab\\u001b[31m <script>\"\n");
      Logger logger = Logger.getLogger(FileSystemTeamFolder.class.getName());
      List<String> warnings = new ArrayList<>();
      Handler handler = new Handler() {
         @Override
         public void publish(LogRecord record) {
            warnings.add(record.getLevel() + " " + record.getMessage());
         }

         @Override
         public void flush() {
         }

         @Override
         public void close() {
         }
      };
      logger.addHandler(handler);
      try {
         FileSystemTeamFolder folder = folder();
         assertEquals(List.of(PrimarySource.MICROCKS, PrimarySource.GIT, PrimarySource.GIT),
               List.of(folder.primarySource(PAYMENTS), folder.primarySource(CLAIMS), folder.primarySource(CLAIMS)));
      } finally {
         logger.removeHandler(handler);
      }
      assertEquals(List.of("WARNING The primary source of " + CLAIMS.value()
            + " is unknown (gitlab31mscript): the repository stays primary"), warnings);
   }

   @Test
   void aConfigurationLinkedToAnotherTeamsFileDesignatesNoPrimarySource() throws IOException {
      write(CLAIMS, "config.yaml", "sources:\n  primary: microcks\n");
      Path foundry = Files.createDirectories(directory.resolve("payments-team/.foundry"));
      Files.createSymbolicLink(foundry.resolve("config.yaml"), directory.resolve("claims-team/.foundry/config.yaml"));

      assertEquals(PrimarySource.GIT, folder().primarySource(PAYMENTS));
   }

   // E4.2, rank 4: the .yaml and .yml files of .foundry/memory/ in file-name
   // order, read again at every call; their texts for a promotion
   @Test
   void readsTheMemoryFilesInNameOrderAndTheirTexts() throws IOException {
      write(PAYMENTS, "memory/customers.yaml", "customer.id:\n  - CUS-10001\n");
      write(PAYMENTS, "memory/a-status.yml", "order.status: [SOLD_OUT]\n");
      write(PAYMENTS, "memory/notes.txt", "not a memory file\n");

      assertEquals(
            List.of(new TeamDictionary(new DictionaryName("a-status.yml"), "order.status", List.of("SOLD_OUT")),
                  new TeamDictionary(new DictionaryName("customers.yaml"), "customer.id", List.of("CUS-10001"))),
            folder().readMemory(PAYMENTS));
      assertEquals(Optional.of("customer.id:\n  - CUS-10001\n"),
            folder().memoryText(PAYMENTS, new DictionaryName("customers.yaml")));
      assertEquals(Optional.empty(), folder().memoryText(PAYMENTS, new DictionaryName("notes.txt")));
      assertEquals(Optional.empty(), folder().memoryText(PAYMENTS, new DictionaryName("../config.yaml")));
      assertEquals(List.of(), folder().readMemory(CLAIMS));
      assertEquals(Optional.empty(), folder().memoryText(CLAIMS, new DictionaryName("customers.yaml")));
   }

   @Test
   void aMemoryFileOfAnotherShapeIsNotReadable() throws IOException {
      write(PAYMENTS, "memory/customers.yaml", "customer.id: CUS-10001\n");

      assertEquals(new DictionaryName("customers.yaml"),
            assertThrows(MemoryFileNotReadable.class, () -> folder().readMemory(PAYMENTS)).name());
   }

   // §11 Isolation: a memory file linked to another team's file is not read
   @Test
   void aMemoryFileLinkedToAnotherTeamsFileIsNotReadable() throws IOException {
      write(CLAIMS, "memory/claims.yaml", "claim.id:\n  - C-1042\n");
      Path link = directory.resolve("payments-team/.foundry/memory/claims.yaml");
      Files.createDirectories(link.getParent());
      Files.createSymbolicLink(link, directory.resolve("claims-team/.foundry/memory/claims.yaml"));

      assertEquals(new DictionaryName("claims.yaml"),
            assertThrows(MemoryFileNotReadable.class, () -> folder().readMemory(PAYMENTS)).name());
      assertThrows(MemoryFileNotReadable.class, () -> folder().memoryText(PAYMENTS, new DictionaryName("claims.yaml")));
   }

   @Test
   void readsTheAlgorithmsSwitchedOffInFlowStyleAndInBlockStyle() throws IOException {
      write(PAYMENTS, "config.yaml", "seed: 1\ndisabledAlgorithms: [boundary.values, \"state.transitions\"]\n");
      write(CLAIMS, "config.yaml",
            "disabledAlgorithms:\n  - equivalence.partitions # none\n  - 'path.naming'\nseed: 1\n");

      assertEquals(List.of("boundary.values", "state.transitions"), names(PAYMENTS));
      assertEquals(List.of("equivalence.partitions", "path.naming"), names(CLAIMS));
   }

   @ParameterizedTest
   @ValueSource(strings = {"seed: 1\n", "disabledAlgorithms: boundary.values\n", "disabledAlgorithms:\n",
         "disabledAlgorithms: [1, {a: b}, boundary.values]\n", "disabledAlgorithms: [unclosed\n", "{{{ not yaml"})
   void switchesOnlyTheTextualNamesOfAListOff(String configuration) throws IOException {
      write(PAYMENTS, "config.yaml", configuration);

      assertEquals(configuration.contains("[1,") ? List.of("boundary.values") : List.of(), names(PAYMENTS));
   }

   @Test
   void switchesNothingOffWithoutConfigurationOrWithOneThatIsNotUtf8Text() throws IOException {
      assertEquals(List.of(), names(PAYMENTS));
      Path file = directory.resolve(CLAIMS.value()).resolve(".foundry").resolve("config.yaml");
      Files.createDirectories(file.getParent());
      Files.write(file, new byte[]{'d', 'i', 's', 'a', 'b', 'l', 'e', 'd', 'A', 'l', 'g', 'o', 'r', 'i', 't', 'h', 'm',
            's', ':', ' ', '[', 'a', (byte) 0xff, (byte) 0xfe, ']', '\n'});

      assertEquals(List.of(), names(CLAIMS));
   }

   private List<String> names(TeamSpaceId teamSpace) {
      return folder().disabledAlgorithms(teamSpace).names().stream().map(name -> name.value()).toList();
   }

   private FileSystemTeamFolder folder() {
      return new FileSystemTeamFolder(directory);
   }

   private void write(TeamSpaceId teamSpace, String path, String content) throws IOException {
      Path file = directory.resolve(teamSpace.value()).resolve(".foundry").resolve(path);
      Files.createDirectories(file.getParent());
      Files.writeString(file, content);
   }
}
