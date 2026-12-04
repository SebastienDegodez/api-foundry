package io.github.qa.foundry.application.feature.teamfolderediting;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.proposal.command.DictionaryEdit;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import org.junit.jupiter.api.Test;

/**
 * The no-secret check of E1.10 on every team folder change (E5.3, E4.2): a
 * dictionary edit carrying a token, or a pull request text naming one, is
 * blocked before any pull request is prepared.
 */
class TeamFolderSecretTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");
   private static final String TOKEN = "ghp_" + "a".repeat(36);

   private final InMemoryTeamFolderTexts folder = new InMemoryTeamFolderTexts();

   @Test
   void aTokenInTheEditedDictionaryIsBlocked() {
      folder.dictionary(TEAM, "pastry-names.csv", "name\nEclair\n");

      assertThrows(DeliveryBlocked.class, () -> preview(wording("Modifier")).handle(new PreviewTeamFolderChange(TEAM,
            new DictionaryEdit("pastry-names.csv", "name\nEclair\n" + TOKEN + "\n"), new Reviewer("claire"))));
   }

   @Test
   void aTokenInThePullRequestTextIsBlockedAndACleanChangeIsPreviewed() {
      folder.dictionary(TEAM, "pastry-names.csv", "name\nEclair\n");
      DictionaryEdit edit = new DictionaryEdit("pastry-names.csv", "name\nEclair\nParis-Brest\n");

      assertThrows(DeliveryBlocked.class,
            () -> preview(wording(TOKEN)).handle(new PreviewTeamFolderChange(TEAM, edit, new Reviewer("claire"))));
      assertEquals(".foundry/dictionaries/pastry-names.csv", preview(wording("Modifier"))
            .handle(new PreviewTeamFolderChange(TEAM, edit, new Reviewer("claire"))).path());
   }

   private PreviewTeamFolderChangeHandler preview(TeamFolderWording wording) {
      return new PreviewTeamFolderChangeHandler(new ReviseTeamFolder(folder), teamSpace -> Language.FRENCH, wording);
   }

   private static TeamFolderWording wording(String title) {
      return new TeamFolderWording() {
         @Override
         public String title(Language language, String path) {
            return title + " " + path;
         }

         @Override
         public String body(Language language, String author, int addedLines, int removedLines) {
            return "Modifié dans Foundry par " + author;
         }
      };
   }
}
