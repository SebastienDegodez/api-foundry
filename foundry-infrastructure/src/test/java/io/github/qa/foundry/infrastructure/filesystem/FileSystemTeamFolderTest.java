package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.TeamConfiguration;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The team folders of an instance, read from disk (teamcontext.md § Gateway).
 */
class FileSystemTeamFolderTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   @TempDir
   Path directory;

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

   @Test
   void aSeedWrittenAsAListIsNoSeed() throws IOException {
      write(PAYMENTS, "config.yaml", "seed:\n  - 4211\n");

      assertEquals(Optional.empty(), folder().configuration(PAYMENTS).seed());
   }

   @Test
   void anEmptyConfigurationHasNoSeed() throws IOException {
      write(PAYMENTS, "config.yaml", "");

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

   private FileSystemTeamFolder folder() {
      return new FileSystemTeamFolder(directory);
   }

   private void write(TeamSpaceId teamSpace, String path, String content) throws IOException {
      Path file = directory.resolve(teamSpace.value()).resolve(".foundry").resolve(path);
      Files.createDirectories(file.getParent());
      Files.writeString(file, content);
   }
}
