package io.github.qa.foundry.application.feature.teamfolderediting;

import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.application.teamcontext.port.TeamRepositories;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolderHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.EditableDictionary;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A dictionary a generation cannot read is still shown, with no field and no
 * value, and a threshold that is not one as written, so that both can be fixed
 * in the web page (E5.3).
 */
class RetrieveTeamFolderTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");

   private final InMemoryTeamFolderTexts folder = new InMemoryTeamFolderTexts();

   @Test
   void listsAnUnreadableDictionaryWithItsTextAndNoValue() {
      folder.dictionary(TEAM, "broken.csv", "\n");
      folder.dictionary(TEAM, "pastry-names.csv", "name\nEclair\n");

      assertEquals(
            List.of(new EditableDictionary("broken.csv", "", 0, "\n"),
                  new EditableDictionary("pastry-names.csv", "name", 1, "name\nEclair\n")),
            new RetrieveTeamFolderHandler(folder, folder, teamSpace -> AllowedRepositories.none(),
                  AdminBindings.declaredAndBound(teamSpace -> AllowedRepositories.none()))
                  .handle(new RetrieveTeamFolder(TEAM)).dictionaries());
   }

   @Test
   void listsADictionaryWhoseTextCannotBeReadWithNoText() {
      folder.dictionary(TEAM, "linked.csv", "name\nEclair\n");
      TeamFolderFiles refusing = new TeamFolderFiles() {
         @Override
         public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
            throw new DictionaryNotReadable(dictionary);
         }

         @Override
         public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
            return Optional.empty();
         }

         @Override
         public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
            return folder.readDictionary(dictionary, text);
         }
      };

      assertEquals(List.of(new EditableDictionary("linked.csv", "", 0, "")),
            new RetrieveTeamFolderHandler(folder, refusing, teamSpace -> AllowedRepositories.none(),
                  AdminBindings.declaredAndBound(teamSpace -> AllowedRepositories.none()))
                  .handle(new RetrieveTeamFolder(TEAM)).dictionaries());
   }

   @Test
   void givesAThresholdThatIsNotOneAsWrittenSoThatItCanBeFixed() {
      folder.configuration(TEAM, "confidenceThreshold: high\n");

      TeamFolderOverview overview = new RetrieveTeamFolderHandler(folder, folder,
            teamSpace -> AllowedRepositories.none(),
            AdminBindings.declaredAndBound(teamSpace -> AllowedRepositories.none()))
            .handle(new RetrieveTeamFolder(TEAM));

      assertEquals("high", overview.confidenceThreshold());
      assertFalse(overview.confidenceThresholdValid());
   }

   @Test
   void listsOnlyTheRepositoriesAnAdministratorBoundToTheTeamSpace() {
      RepositoryName bound = new RepositoryName(Forge.GITHUB, "payments/order-api");
      RepositoryName named = new RepositoryName(Forge.GITHUB, "claims/claims-api");
      TeamRepositories settings = teamSpace -> new AllowedRepositories(List.of(bound, named));
      RepositoryAccess access = new RepositoryAccess(settings,
            teamSpace -> new BoundRepositories(List.of(new RepositoryScope(Forge.GITHUB, "payments/*"))));

      TeamFolderOverview overview = new RetrieveTeamFolderHandler(folder, folder, settings, access)
            .handle(new RetrieveTeamFolder(TEAM));

      assertEquals(List.of("payments/order-api"),
            overview.repositories().stream().map(repository -> repository.name()).toList());
   }
}
