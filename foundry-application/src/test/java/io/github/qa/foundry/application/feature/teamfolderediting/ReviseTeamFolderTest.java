package io.github.qa.foundry.application.feature.teamfolderediting;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.TeamFolderRevision;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotFound;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotFound;
import org.junit.jupiter.api.Test;

/**
 * The revision of a team folder file keeps what the person did not change: the
 * line endings of a dictionary, a configuration of the team space's own (E5.3,
 * §11 Isolation).
 */
class ReviseTeamFolderTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   private final InMemoryTeamFolderTexts folder = new InMemoryTeamFolderTexts();
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder);

   // The web page sends \n endings: a CRLF dictionary keeps its own
   @Test
   void writesAnEditedDictionaryWithTheLineEndingsOfItsFile() {
      folder.dictionary(TEAM, "pastry-names.csv", "name\r\nEclair\r\n");

      TeamFolderRevision revision = revise.dictionary(TEAM, "pastry-names.csv", "name\nEclair\nParis-Brest\n");

      assertEquals("name\r\nEclair\r\nParis-Brest\r\n", revision.revised());
      assertEquals("name\r\nEclair\r\n", revision.current());
   }

   @Test
   void aBlankDictionaryNameIsADictionaryNotFound() {
      DictionaryNotFound refused = assertThrows(DictionaryNotFound.class,
            () -> revise.dictionary(TEAM, " ", "name\nEclair\n"));

      assertEquals(" ", refused.name());
   }

   @Test
   void aDictionaryTheTeamSpaceDoesNotHaveIsNotFound() {
      assertEquals("iban-fr.csv",
            assertThrows(DictionaryNotFound.class, () -> revise.dictionary(TEAM, "iban-fr.csv", "payment.iban\nFR76\n"))
                  .name());
   }

   // Revising an empty text would replace the whole file
   @Test
   void aThresholdIsNotRevisedWithoutAConfigurationOfTheTeamSpace() {
      assertThrows(ConfigurationNotFound.class, () -> revise.confidenceThreshold(TEAM, "0.90"));
   }
}
