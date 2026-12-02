package io.github.qa.foundry.infrastructure.teamspace;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;

/** E1.21: each team space writes its pull requests in its own prLanguage. */
class TeamFolderPullRequestLanguagesTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");

   @TempDir
   Path teamSpaces;

   @ParameterizedTest(name = "prLanguage: {0} → {1}")
   @CsvSource({"fr, FRENCH", "en, ENGLISH"})
   void eachTeamSpaceWritesInThePrLanguageOfItsConfiguration(String prLanguage, Language language) throws IOException {
      Path foundry = Files.createDirectories(teamSpaces.resolve("payments-team/.foundry"));
      Files.writeString(foundry.resolve("config.yaml"), "seed: 4211\nprLanguage: " + prLanguage + "\n");

      assertEquals(language, languages().of(PAYMENTS));
   }

   @Test
   void aTeamSpaceWhoseConfigurationNamesNoLanguageWritesInEnglish() {
      assertEquals(Language.ENGLISH, languages().of(PAYMENTS));
   }

   private TeamFolderPullRequestLanguages languages() {
      return new TeamFolderPullRequestLanguages(new FileSystemTeamFolder(teamSpaces));
   }
}
