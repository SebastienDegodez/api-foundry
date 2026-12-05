package io.github.qa.foundry.application.feature.teamfolderediting;

import io.github.qa.foundry.domain.teamcontext.TeamBinding;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.domain.teamcontext.BoundRepositories;
import io.github.qa.foundry.domain.shared.RepositoryOwnedByAnotherTeam;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.proposal.command.ConfidenceThresholdEdit;
import io.github.qa.foundry.application.proposal.command.DictionaryEdit;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.command.TeamFolderEdit;
import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamFolderHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamFolderOverview.EditableDictionary;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.DictionaryLineEmpty;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.function.Supplier;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of team-folder-editing.feature: Claire's team folder held as texts
 * in memory, the edits entering through the use cases of Team context
 * ({@code RetrieveTeamFolder}) and of Proposal and decision
 * ({@code PreviewTeamFolderChange}, {@code OpenTeamFolderPullRequest}), and an
 * in-memory delivery port recording each pull request. The files read on disk
 * and the pull request opened in GitHub simulated by Microcks are proven by the
 * foundry-app tests. Scenario names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class TeamFolderEditingSteps {
   private static final TeamSpaceId CLAIRE_TEAM = new TeamSpaceId("payments-team");
   private static final Reviewer CLAIRE = new Reviewer("Claire");
   private static final String CONFIGURATION = "seed: 4211\nprLanguage: fr\nconfidenceThreshold: %s\n"
         + "repositories:\n  github:\n    - payments/order-api\n";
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

   private final InMemoryTeamFolderTexts folder = new InMemoryTeamFolderTexts();
   private final RecordingPullRequestForge forge = new RecordingPullRequestForge();
   private final List<TeamBinding> bindings = new ArrayList<>(
         List.of(new TeamBinding(CLAIRE_TEAM, new RepositoryScope(Forge.GITHUB, "payments/order-api"))));
   private final RepositoryAccess access = new RepositoryAccess(
         teamSpace -> CLAIRE_TEAM.equals(teamSpace)
               ? new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, "payments/order-api")))
               : AllowedRepositories.none(),
         teamSpace -> new BoundRepositories(bindings.stream().filter(binding -> binding.teamSpace().equals(teamSpace))
               .map(TeamBinding::scope).toList()));
   private final IdentifyRepositoryOwnerHandler owners = new IdentifyRepositoryOwnerHandler(
         () -> new RepositoryOwners(bindings));
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder);
   private final RetrieveTeamFolderHandler retrieveTeamFolder = new RetrieveTeamFolderHandler(folder, folder,
         teamSpace -> AllowedRepositories.none(), access);
   private final PreviewTeamFolderChangeHandler previewChange = new PreviewTeamFolderChangeHandler(revise,
         teamSpace -> Language.FRENCH, WORDING);
   private final OpenTeamFolderPullRequestHandler openPullRequest = new OpenTeamFolderPullRequestHandler(access, owners,
         revise, teamSpace -> Language.FRENCH, WORDING, forge);

   private String dictionary;
   private String dictionaryText;
   private String configuration;
   private int valuesBefore;
   private TeamFolderChangePreview preview;
   private final List<RuntimeException> refusals = new ArrayList<>();

   @Given("^le dictionnaire « (.+) » de l'équipe de Claire, champ « (.+) », avec (\\D.*)$")
   public void theDictionaryWithTheseValues(String name, String field, String values) {
      store(name, field, Arrays.asList(values.split(", ")));
   }

   @Given("^le dictionnaire « (.+) » de l'équipe de Claire, champ « (.+) », avec (\\d+) valeurs$")
   public void theDictionaryWithThisManyValues(String name, String field, int count) {
      store(name, field, IntStream.rangeClosed(1, count).mapToObj(value -> "Valeur " + value).toList());
   }

   @Given("^la configuration de l'équipe de Claire avec le seuil de confiance « (.+) »$")
   public void theConfigurationWithTheThreshold(String threshold) {
      configuration = CONFIGURATION.formatted(threshold);
      folder.configuration(CLAIRE_TEAM, configuration);
   }

   @When("^Claire y ajoute la valeur « (.+) » et prévisualise la PR$")
   public void claireAddsTheValueAndPreviews(String value) {
      valuesBefore = retrieveTeamFolder.handle(new RetrieveTeamFolder(CLAIRE_TEAM)).dictionaries().stream()
            .filter(editable -> editable.name().equals(dictionary)).mapToInt(EditableDictionary::values).findFirst()
            .orElse(-1);
      preview = attempt(() -> previewChange.handle(new PreviewTeamFolderChange(CLAIRE_TEAM,
            new DictionaryEdit(dictionary, dictionaryText + value + "\n"), CLAIRE)));
   }

   @When("^Claire y ajoute une ligne vide en (\\d+) puis la valeur « (.+) » et valide$")
   public void claireAddsAnEmptyLineThenAValue(int line, String value) {
      assertEquals(line - 1, dictionaryText.lines().count(), "the empty line comes right after the last one");
      TeamFolderEdit edit = new DictionaryEdit(dictionary, dictionaryText + "\n" + value + "\n");
      preview = attempt(() -> previewChange.handle(new PreviewTeamFolderChange(CLAIRE_TEAM, edit, CLAIRE)));
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(CLAIRE_TEAM, edit, CLAIRE,
            RepositoryBranch.of(Forge.GITHUB, "payments/order-api", "main"))));
   }

   @Given("^l'administrateur a lié « (.+) » à l'équipe de Claire et « (.+) » à l'équipe « (.+) »$")
   public void theAdministratorBoundOverlappingScopes(String claireScope, String otherScope, String otherTeam) {
      bindings.clear();
      bindings.add(new TeamBinding(CLAIRE_TEAM, new RepositoryScope(Forge.GITHUB, claireScope)));
      bindings.add(new TeamBinding(new TeamSpaceId(otherTeam), new RepositoryScope(Forge.GITHUB, otherScope)));
   }

   @When("^Claire passe le seuil à « (.+) » et ouvre la PR sur la branche « (.+) » du dépôt « (.+) »$")
   public void claireRaisesTheThresholdAndOpens(String threshold, String branch, String repository) {
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(CLAIRE_TEAM,
            new ConfidenceThresholdEdit(threshold), CLAIRE, RepositoryBranch.of(Forge.GITHUB, repository, branch))));
   }

   @Then("^la prévisualisation modifie le seul fichier « (.+) »$")
   public void thePreviewChangesTheOnlyFile(String path) {
      assertNotNull(preview, () -> "refused: " + refusals);
      assertEquals(path, preview.path());
   }

   @Then("^elle ajoute la seule ligne « (.+) » et n'en retire aucune$")
   public void itAddsTheOnlyLine(String line) {
      assertEquals(1, preview.addedLines());
      assertEquals(0, preview.removedLines());
      assertEquals(List.of(line), lines(LineKind.ADDED));
      assertEquals(List.of(), lines(LineKind.REMOVED));
   }

   @Then("^le dictionnaire passe de (\\d+) à (\\d+) valeurs$")
   public void theDictionaryGoesFromTo(int before, int after) {
      assertEquals(before, valuesBefore);
      List<String> revised = preview.diff().stream().filter(line -> line.kind() != LineKind.REMOVED).map(DiffLine::text)
            .toList();
      assertEquals(after, revised.size() - 1, "the revised file holds its field, then its values: " + revised);
   }

   @Then("^une PR est ouverte sur « (.+) » avec le seul fichier « (.+) »$")
   public void aPullRequestIsOpenedWithTheOnlyFile(String repository, String path) {
      PullRequestDelivery delivery = onlyDelivery();
      assertEquals(new RepositoryName(Forge.GITHUB, repository), delivery.base().repository());
      assertEquals(List.of(path), delivery.files().paths());
   }

   @Then("^ce fichier porte « (.+) » à la place de « (.+) », ses autres lignes inchangées$")
   public void theFileHoldsTheNewLineInPlaceOfTheOld(String revisedLine, String currentLine) {
      ProposedFile file = onlyDelivery().files().stream().findFirst().orElseThrow();
      assertTrue(configuration.contains(currentLine + "\n"), configuration);
      assertEquals(configuration.replace(currentLine + "\n", revisedLine + "\n"), file.content());
   }

   @Then("^l'édition est refusée avec la ligne vide (\\d+) de « (.+) »$")
   public void theEditIsRefusedWithTheEmptyLine(int line, String name) {
      assertEquals(2, refusals.size(), "the preview and the opening are both refused: " + refusals);
      refusals.forEach(refusal -> {
         DictionaryLineEmpty empty = assertInstanceOf(DictionaryLineEmpty.class, refusal);
         assertEquals(name, empty.name().value());
         assertEquals(line, empty.line());
      });
   }

   @Then("^aucune PR n'est préparée$")
   public void noPullRequestIsPrepared() {
      assertNull(preview);
      assertEquals(List.of(), forge.opened());
   }

   @Then("^le dépôt « (.+) » n'est pas atteint, comme un dépôt où la GitHub App n'est pas installée$")
   public void theRepositoryIsNotReached(String repository) {
      assertEquals(1, refusals.size(), () -> "refusals: " + refusals);
      ForgeRepositoryNotFound notFound = assertInstanceOf(ForgeRepositoryNotFound.class, refusals.getFirst());
      assertEquals(repository, notFound.base().repository().value());
   }

   @Then("^le dépôt « (.+) » est refusé comme celui de l'équipe « (.+) »$")
   public void theRepositoryIsAnotherTeams(String repository, String owner) {
      assertEquals(1, refusals.size(), () -> "refusals: " + refusals);
      RepositoryOwnedByAnotherTeam refused = assertInstanceOf(RepositoryOwnedByAnotherTeam.class, refusals.getFirst());
      assertEquals(repository, refused.repository().value());
      assertEquals(List.of(new TeamSpaceId(owner)), refused.owner().teams());
   }

   private void store(String name, String field, List<String> values) {
      dictionary = name;
      dictionaryText = field + "\n" + values.stream().map(value -> value + "\n").collect(Collectors.joining());
      folder.dictionary(CLAIRE_TEAM, name, dictionaryText);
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
