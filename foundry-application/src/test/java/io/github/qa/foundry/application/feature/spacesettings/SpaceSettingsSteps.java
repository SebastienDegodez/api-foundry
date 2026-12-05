package io.github.qa.foundry.application.feature.spacesettings;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.SpaceSettingsEdit;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettings;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.SpaceSettings;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.RetentionBound;
import io.github.qa.foundry.domain.teamcontext.RetentionDaysInvalid;
import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.function.Supplier;

/**
 * Bindings of space-settings.feature: Karim's team folder held as texts in
 * memory, the settings read through Team context
 * ({@code RetrieveSpaceSettings}) and changed through the team folder circuit
 * of Proposal and decision ({@code PreviewTeamFolderChange},
 * {@code OpenTeamFolderPullRequest}) with an in-memory forge recording each
 * pull request. The configuration read on disk, the outputs, the Microcks
 * connection and the pull request opened in GitHub simulated by Microcks are
 * proven by the foundry-app tests. Scenario names start with their number (S1_,
 * S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class SpaceSettingsSteps {
   private static final TeamSpaceId KARIM_TEAM = new TeamSpaceId("payments-team");
   private static final Reviewer KARIM = new Reviewer("Karim");
   private static final String HEAD = "seed: 4211\n";
   private static final String TAIL = "confidenceThreshold: 0.80\nrepositories:\n  github:\n    - payments/order-api\n";
   private static final Map<String, RetentionBound> BOUNDS = Map.of("au plus 30", RetentionBound.MAXIMUM, "au moins 1",
         RetentionBound.MINIMUM, "de 1 à 30", RetentionBound.RANGE);
   private static final TeamFolderWording WORDING = new TeamFolderWording() {
      @Override
      public String title(Language language, String path) {
         return "Modifier " + path;
      }

      @Override
      public String body(Language language, String author, int addedLines, int removedLines) {
         return "Modifié dans Foundry par " + author + " : +" + addedLines + " −" + removedLines;
      }

      @Override
      public String flagged(Language language, String path, String kind) {
         return "Attention : " + path + " (" + kind + ")";
      }
   };

   private final InMemorySpaceFolder folder = new InMemorySpaceFolder();
   private final RecordingForge forge = new RecordingForge();
   private final List<TeamBinding> bindings = List
         .of(new TeamBinding(KARIM_TEAM, new RepositoryScope(Forge.GITHUB, "payments/order-api")));
   private final RepositoryAccess access = new RepositoryAccess(
         teamSpace -> KARIM_TEAM.equals(teamSpace)
               ? new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, "payments/order-api")))
               : AllowedRepositories.none(),
         teamSpace -> new BoundRepositories(bindings.stream().filter(binding -> binding.teamSpace().equals(teamSpace))
               .map(TeamBinding::scope).toList()));
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder);
   private final RetrieveSpaceSettingsHandler retrieveSettings = new RetrieveSpaceSettingsHandler(folder);
   private final PreviewTeamFolderChangeHandler previewChange = new PreviewTeamFolderChangeHandler(revise,
         teamSpace -> Language.FRENCH, WORDING);
   private final OpenTeamFolderPullRequestHandler openPullRequest = new OpenTeamFolderPullRequestHandler(access,
         new IdentifyRepositoryOwnerHandler(() -> new RepositoryOwners(bindings)), revise, teamSpace -> Language.FRENCH,
         WORDING, forge);

   private String configuration;
   private SpaceSettings settings;
   private TeamFolderChangePreview preview;
   private final List<RuntimeException> refusals = new ArrayList<>();

   @Given("^la configuration de l'espace de Karim avec la langue « ([^»]+) » et une rétention de (\\d+) jours$")
   public void theConfigurationWithLanguageAndRetention(String language, int days) {
      store(HEAD + "prLanguage: " + language + "\n" + "traffic:\n  retentionDays: " + days + "\n" + TAIL);
   }

   @Given("^la configuration de l'espace de Karim sans langue ni rétention$")
   public void theConfigurationWithoutLanguageNorRetention() {
      store(HEAD + TAIL);
   }

   @When("^Karim ouvre les Réglages$")
   public void karimOpensTheSettings() {
      settings = retrieveSettings.handle(new RetrieveSpaceSettings(KARIM_TEAM));
   }

   @When("^Karim passe la rétention à « ([^»]+) » et prévisualise la PR$")
   public void karimChangesTheRetentionAndPreviews(String days) {
      preview = attempt(() -> previewChange
            .handle(new PreviewTeamFolderChange(KARIM_TEAM, new SpaceSettingsEdit(null, days), KARIM)));
   }

   @When("^Karim passe la rétention à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void karimChangesTheRetentionAndOpens(String days, String branch, String repository) {
      open(new SpaceSettingsEdit(null, days), branch, repository);
   }

   @When("^Karim passe la langue à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void karimChangesTheLanguageAndOpens(String language, String branch, String repository) {
      open(new SpaceSettingsEdit(language, null), branch, repository);
   }

   @When("^Karim passe la langue à « ([^»]+) » et la rétention à « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void karimChangesBothAndOpens(String language, String days, String branch, String repository) {
      open(new SpaceSettingsEdit(language, days), branch, repository);
   }

   @Then("^la langue des PR et rapports affichée est « ([^»]+) »$")
   public void theLanguageShownIs(String language) {
      assertEquals(language, settings.language());
      assertEquals(true, settings.languageValid());
   }

   @Then("^la rétention affichée est de (\\d+) jours, (valide|invalide), entre (\\d+) et (\\d+) jours$")
   public void theRetentionShownIs(String days, String validity, int minimum, int maximum) {
      assertEquals(days, settings.retentionDays());
      assertEquals("valide".equals(validity), settings.retentionValid());
      assertEquals(minimum, settings.retentionMinimum());
      assertEquals(maximum, settings.retentionMaximum());
   }

   @Then("^la prévisualisation des réglages modifie le seul fichier « ([^»]+) »$")
   public void thePreviewChangesTheOnlyFile(String path) {
      assertNotNull(preview, () -> "refused: " + refusals);
      assertEquals(path, preview.path());
   }

   @Then("^elle retire la seule ligne « ([^»]+) » et ajoute la seule ligne « ([^»]+) »$")
   public void itReplacesTheOnlyLine(String removed, String added) {
      assertEquals(List.of(removed), lines(LineKind.REMOVED));
      assertEquals(List.of(added), lines(LineKind.ADDED));
   }

   @Then("^elle ajoute les seules lignes « ([^»]+) » et « ([^»]+) » à la fin du fichier$")
   public void itAddsTheOnlyLinesAtTheEnd(String first, String second) {
      assertEquals(List.of(), lines(LineKind.REMOVED));
      assertEquals(List.of(first, second), lines(LineKind.ADDED));
      List<DiffLine> diff = preview.diff();
      assertEquals(List.of(first, second),
            diff.subList(diff.size() - 2, diff.size()).stream().map(DiffLine::text).toList());
   }

   @Then("^rien n'est écrit tant que Karim n'ouvre pas la PR$")
   public void nothingIsWritten() {
      assertEquals(configuration, folder.configurationText(KARIM_TEAM).orElseThrow());
      assertEquals(List.of(), forge.opened());
   }

   @Then("^une PR des réglages est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")
   public void aPullRequestIsOpenedWithTheOnlyFile(String repository, String path) {
      PullRequestDelivery delivery = onlyDelivery();
      assertEquals(new RepositoryName(Forge.GITHUB, repository), delivery.base().repository());
      assertEquals(List.of(path), delivery.files().paths());
   }

   @Then("^ce fichier porte « ([^»]+) » et « ([^»]+) », ses autres lignes inchangées$")
   public void theFileHoldsBothLines(String language, String retention) {
      ProposedFile file = onlyDelivery().files().stream().findFirst().orElseThrow();
      assertEquals(configuration.replace("prLanguage: fr\n", language + "\n").replace("  retentionDays: 30\n",
            retention + "\n"), file.content());
   }

   @Then("^la rétention « ([^»]+) » est refusée en nommant la borne « ([^»]+) »$")
   public void theRetentionIsRefusedNamingTheBound(String days, String bound) {
      assertEquals(1, refusals.size(), () -> "refusals: " + refusals);
      RetentionDaysInvalid refused = assertInstanceOf(RetentionDaysInvalid.class, refusals.getFirst());
      assertEquals(days, refused.text());
      assertEquals(BOUNDS.get(bound), refused.bound());
   }

   @Then("^la langue « ([^»]+) » est refusée$")
   public void theLanguageIsRefused(String language) {
      assertEquals(1, refusals.size(), () -> "refusals: " + refusals);
      PrLanguageNotSupported refused = assertInstanceOf(PrLanguageNotSupported.class, refusals.getFirst());
      assertEquals(language, refused.language());
   }

   @Then("^le dépôt « ([^»]+) » n'est pas atteint$")
   public void theRepositoryIsNotReached(String repository) {
      assertEquals(1, refusals.size(), () -> "refusals: " + refusals);
      ForgeRepositoryNotFound notFound = assertInstanceOf(ForgeRepositoryNotFound.class, refusals.getFirst());
      assertEquals(repository, notFound.base().repository().value());
   }

   @Then("^aucune PR des réglages n'est préparée$")
   public void noPullRequestIsPrepared() {
      assertNull(preview);
      assertEquals(List.of(), forge.opened());
   }

   private void store(String text) {
      configuration = text;
      folder.configuration(KARIM_TEAM, text);
   }

   private void open(SpaceSettingsEdit edit, String branch, String repository) {
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(KARIM_TEAM, edit, KARIM,
            RepositoryBranch.of(Forge.GITHUB, repository, branch))));
   }

   private <T> T attempt(Supplier<T> action) {
      try {
         return action.get();
      } catch (RuntimeException refused) {
         refusals.add(refused);
         return null;
      }
   }

   private List<String> lines(LineKind kind) {
      return preview.diff().stream().filter(line -> line.kind() == kind).map(DiffLine::text).toList();
   }

   private PullRequestDelivery onlyDelivery() {
      List<PullRequestDelivery> deliveries = forge.opened();
      assertEquals(1, deliveries.size(), () -> "refusals: " + refusals);
      return deliveries.getFirst();
   }
}
