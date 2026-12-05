package io.github.qa.foundry.application.feature.teamfolderediting;

import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.proposal.api.CheckIssue;
import io.github.qa.foundry.application.proposal.command.DictionaryAddition;
import io.github.qa.foundry.application.proposal.command.DictionaryEdit;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The no-secret check of E1.10 on every team folder change (E5.3, E4.2): a
 * dictionary edit carrying a token, or a pull request text naming one, is
 * blocked before any pull request is prepared; a credential in a team
 * dictionary, the team's own test data, is only flagged: the preview shows it
 * and the pull request still opens, its body warning the reviewers.
 */
class TeamFolderSecretTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");
   private static final String LOGINS = "user.password:\n  - <password>\n";
   private static final RepositoryName ORDER_API = new RepositoryName(Forge.GITHUB, "payments/order-api");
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

   @Test
   void aCredentialInTheEditedDictionaryIsFlaggedAndThePreviewCarriesTheFlag() {
      folder.dictionary(TEAM, "test-logins.yaml", LOGINS);

      TeamFolderChangePreview preview = preview(wording("Modifier")).handle(new PreviewTeamFolderChange(TEAM,
            new DictionaryEdit("test-logins.yaml", LOGINS + "  - Test1234!\n"), new Reviewer("claire")));

      assertEquals(List.of(new CheckIssue("SecretSuspected", ".foundry/dictionaries/test-logins.yaml", "password")),
            preview.flags());
      assertEquals("Modifié dans Foundry par claire\n\nAttention : .foundry/dictionaries/test-logins.yaml (password)",
            preview.body());
   }

   @Test
   void aCleanChangeCarriesNoFlagAndItsBodyNoWarning() {
      folder.dictionary(TEAM, "test-logins.yaml", LOGINS);

      TeamFolderChangePreview preview = preview(wording("Modifier")).handle(new PreviewTeamFolderChange(TEAM,
            new DictionaryEdit("test-logins.yaml", LOGINS + "  - ${PASSWORD}\n"), new Reviewer("claire")));

      assertEquals(List.of(), preview.flags());
      assertEquals("Modifié dans Foundry par claire", preview.body());
   }

   @Test
   void aFlaggedDictionaryChangeStillOpensItsPullRequestWithTheWarning() {
      folder.dictionary(TEAM, "test-logins.yaml", LOGINS);
      RecordingPullRequestForge forge = new RecordingPullRequestForge();
      OpenTeamFolderPullRequestHandler open = new OpenTeamFolderPullRequestHandler(
            AdminBindings.declaredAndBound(teamSpace -> new AllowedRepositories(List.of(ORDER_API))),
            new IdentifyRepositoryOwnerHandler(RepositoryOwners::none), new ReviseTeamFolder(folder),
            teamSpace -> Language.FRENCH, wording("Modifier"), forge);

      open.handle(
            new OpenTeamFolderPullRequest(TEAM, new DictionaryEdit("test-logins.yaml", LOGINS + "  - Test1234!\n"),
                  new Reviewer("claire"), RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main")));

      assertEquals(1, forge.opened().size());
      assertEquals("Modifié dans Foundry par claire\n\nAttention : .foundry/dictionaries/test-logins.yaml (password)",
            forge.opened().getFirst().description().body().value());
   }

   // Only a dictionary a person writes is relaxed: a value observed in traffic
   // promoted into a dictionary of passwords is still refused, before any pull
   // request is prepared
   @Test
   void aTrafficValuePromotedIntoAPasswordDictionaryIsStillBlocked() {
      folder.dictionary(TEAM, "test-logins.yaml", "user.pwd:\n  - <password>\n");
      RecordingPullRequestForge forge = new RecordingPullRequestForge();
      OpenTeamFolderPullRequestHandler open = new OpenTeamFolderPullRequestHandler(
            AdminBindings.declaredAndBound(teamSpace -> new AllowedRepositories(List.of(ORDER_API))),
            new IdentifyRepositoryOwnerHandler(RepositoryOwners::none), new ReviseTeamFolder(folder),
            teamSpace -> Language.FRENCH, wording("Modifier"), forge);
      DictionaryAddition fromTraffic = new DictionaryAddition("test-logins.yaml", "hunter2");

      DeliveryBlocked previewed = assertThrows(DeliveryBlocked.class, () -> preview(wording("Modifier"))
            .handle(new PreviewTeamFolderChange(TEAM, fromTraffic, new Reviewer("claire"))));
      assertThrows(DeliveryBlocked.class, () -> open.handle(new OpenTeamFolderPullRequest(TEAM, fromTraffic,
            new Reviewer("claire"), RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"))));

      assertEquals(List.of("SecretFound"),
            previewed.failed().getFirst().findings().stream().map(finding -> finding.reason().code()).toList());
      assertEquals(List.of(), forge.opened());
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

         @Override
         public String flagged(Language language, String path, String kind) {
            return "Attention : " + path + " (" + kind + ")";
         }
      };
   }
}
