package io.github.qa.foundry.application.feature.teammemory;

import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.AdminBindings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.MemoryPromotion;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequest;
import io.github.qa.foundry.application.proposal.command.OpenTeamFolderPullRequestHandler;
import io.github.qa.foundry.application.proposal.port.TeamFolderWording;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChange;
import io.github.qa.foundry.application.proposal.query.PreviewTeamFolderChangeHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.proposal.query.TeamFolderChangePreview;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrection;
import io.github.qa.foundry.application.teamcontext.api.RememberCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValue;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValueHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemory;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemoryHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview.ProposedValue;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.AllowedRepositories;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.Map;
import java.util.HashMap;
import java.util.function.Supplier;

/**
 * Bindings of team-memory.feature: Claire's corrections entering Team context
 * through its published {@code RememberCorrection} (the command
 * {@code CorrectItem} calls it once the correction is committed, proven by its
 * unit test and by the foundry-app tests through HTTP), her team's memory read
 * and discarded through the use cases of Team context, the promotion previewed
 * and opened through those of Proposal and decision ({@code
 * PreviewTeamFolderChange}, {@code OpenTeamFolderPullRequest}) onto an
 * in-memory forge, and a generation through {@code GenerateExamples}. Scenario
 * names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class TeamMemorySteps {
   private static final TeamSpaceId CLAIRE_TEAM = new TeamSpaceId("payments-team");
   private static final Reviewer CLAIRE = new Reviewer("Claire");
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

   private final RecordedMemoryJournal journal = new RecordedMemoryJournal();
   private final MemoryTeamFolder folder = new MemoryTeamFolder();
   private final RecordingForge forge = new RecordingForge();
   private final Map<TeamSpaceId, String> repositories = new HashMap<>(Map.of(CLAIRE_TEAM, "payments/order-api"));
   private final RepositoryAccess access = AdminBindings
         .declaredAndBound(teamSpace -> Optional.ofNullable(repositories.get(teamSpace))
               .map(repository -> new AllowedRepositories(List.of(new RepositoryName(Forge.GITHUB, repository))))
               .orElseGet(AllowedRepositories::none));
   private final RememberCorrectionHandler remember = new RememberCorrectionHandler(journal);
   private final RetrieveTeamMemoryHandler retrieveMemory = new RetrieveTeamMemoryHandler(journal, folder);
   private final DiscardLearnedValueHandler discard = new DiscardLearnedValueHandler(journal, folder);
   private final ReviseTeamFolder revise = new ReviseTeamFolder(folder, folder, journal);
   private final PreviewTeamFolderChangeHandler previewChange = new PreviewTeamFolderChangeHandler(revise,
         teamSpace -> Language.FRENCH, WORDING);
   private final OpenTeamFolderPullRequestHandler openPullRequest = new OpenTeamFolderPullRequestHandler(access,
         new IdentifyRepositoryOwnerHandler(RepositoryOwners::none), revise, teamSpace -> Language.FRENCH, WORDING,
         forge);
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(folder), contractReader, (api, examples) -> api.displayName(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());

   private TeamMemoryOverview memory;
   private TeamFolderChangePreview preview;
   private ProposalReview review;
   private final List<RuntimeException> refusals = new ArrayList<>();
   private int correctedProposals = 0;

   @Given("^Claire a corrigé « ([^»]+) » en « ([^»]+) » dans (\\d+) propositions?$")
   public void claireCorrectedTheFieldInProposals(String field, String value, int proposalCount) {
      for (int proposal = 0; proposal < proposalCount; proposal++) {
         correct(field, value);
      }
   }

   @Given("^Claire a corrigé « ([^»]+) » en « ([^»]+) » (\\d+) fois dans la même proposition$")
   public void claireCorrectedTheFieldTimesInOneProposal(String field, String value, int times) {
      String proposal = nextProposal();
      for (int time = 0; time < times; time++) {
         remember.handle(new RememberCorrection(CLAIRE_TEAM, proposal, "request.body." + field, value, CLAIRE.name()));
      }
   }

   @Given("^« ([^»]+) » a autorisé le dépôt « ([^»]+) »$")
   public void theTeamAllowedTheRepository(String teamSpace, String repository) {
      repositories.put(new TeamSpaceId(teamSpace), repository);
   }

   @Given("^le fichier « \\.foundry/memory/([^»]+) » de l'équipe de Claire, champ « ([^»]+) », avec ([^»]+)$")
   public void theMemoryFileOfClairesTeam(String file, String field, String values) {
      folder.store(CLAIRE_TEAM, file, field, List.of(values.split(", ")));
   }

   @Given("^une API Customers dont « créer un client » reçoit un « customer.id » sans exemple$")
   public void anApiCustomersWhoseCustomerIdDeclaresNoExample() {
      contractReader.prepare(CustomerContracts.document(CustomerContracts.customers()).name(),
            CustomerContracts.customers());
   }

   @When("^Claire ouvre la mémoire de son équipe$")
   public void claireOpensHerTeamsMemory() {
      memory = retrieveMemory.handle(new RetrieveTeamMemory(CLAIRE_TEAM));
   }

   @When("^un membre de « ([^»]+) » ouvre la mémoire de son équipe$")
   public void aMemberOfAnotherTeamOpensItsMemory(String teamSpace) {
      memory = retrieveMemory.handle(new RetrieveTeamMemory(new TeamSpaceId(teamSpace)));
   }

   @When("^Claire promeut « ([^»]+) » de « ([^»]+) » et ouvre la PR sur la branche « ([^»]+) » du dépôt « ([^»]+) »$")
   public void clairePromotesAndOpens(String value, String field, String branch, String repository) {
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(CLAIRE_TEAM, new MemoryPromotion(field, value),
            CLAIRE, RepositoryBranch.of(Forge.GITHUB, repository, branch))));
   }

   @When("^Claire promeut « ([^»]+) » de « ([^»]+) » et prévisualise la PR$")
   public void clairePromotesAndPreviews(String value, String field) {
      preview = attempt(() -> previewChange
            .handle(new PreviewTeamFolderChange(CLAIRE_TEAM, new MemoryPromotion(field, value), CLAIRE)));
   }

   @When("^Claire rejette « ([^»]+) » de « ([^»]+) »$")
   public void claireDiscards(String value, String field) {
      discard.handle(new DiscardLearnedValue(CLAIRE_TEAM, field, value, CLAIRE.name()));
   }

   @When("^Claire corrige encore « ([^»]+) » en « ([^»]+) »$")
   public void claireCorrectsAgain(String field, String value) {
      correct(field, value);
   }

   @When("^Claire génère les exemples de l'API Customers$")
   public void claireGeneratesTheExamplesOfApiCustomers() {
      generateExamples.handle(
            new GenerateExamples("memory-1", CLAIRE_TEAM, CustomerContracts.document(CustomerContracts.customers())));
      review = new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(new ProposalId("memory-1"), CLAIRE_TEAM));
   }

   @Then("^la valeur « ([^»]+) » de « ([^»]+) » est proposée à la promotion avec (\\d+) confirmations$")
   public void theValueIsProposedWithConfirmations(String value, String field, int confirmations) {
      assertEquals(List.of(new ProposedValue(field, value, confirmations)), memory.proposed());
   }

   @Then("^aucune valeur n'est proposée à la promotion$")
   public void noValueIsProposed() {
      TeamMemoryOverview read = memory == null ? retrieveMemory.handle(new RetrieveTeamMemory(CLAIRE_TEAM)) : memory;
      assertEquals(List.of(), read.proposed());
   }

   @Then("^la valeur « ([^»]+) » de « ([^»]+) » n'est plus proposée à la promotion$")
   public void theValueIsNoLongerProposed(String value, String field) {
      assertTrue(retrieveMemory.handle(new RetrieveTeamMemory(CLAIRE_TEAM)).proposed().stream()
            .noneMatch(proposed -> proposed.field().equals(field) && proposed.value().equals(value)));
   }

   @Then("^la PR de promotion est ouverte sur « ([^»]+) » avec le seul fichier « ([^»]+) »$")
   public void thePromotionPullRequestIsOpenedWithTheOnlyFile(String repository, String path) {
      assertEquals(List.of(), refusals);
      PullRequestDelivery delivery = forge.opened().getFirst();
      assertEquals(repository, delivery.base().repository().value());
      assertEquals(List.of(path), delivery.files().stream().map(ProposedFile::path).toList());
   }

   @Then("^ce fichier de mémoire ajoute la seule ligne « ([^»]+) » et n'en retire aucune$")
   public void theMemoryFileAddsTheOnlyLine(String line) {
      String revised = forge.opened().getFirst().files().stream().findFirst().orElseThrow().content();
      String current = folder.memoryText(CLAIRE_TEAM, new DictionaryName("customers.yaml")).orElseThrow();
      assertEquals(current + "  " + line + "\n", revised);
   }

   @Then("^la prévisualisation crée le fichier « ([^»]+) » avec les lignes « ([^»]+) » et « ([^»]+) »$")
   public void thePreviewCreatesTheFile(String path, String first, String second) {
      assertNotNull(preview, () -> "refused: " + refusals);
      assertEquals(path, preview.path());
      assertEquals(0, preview.removedLines());
      assertTrue(preview.diff().stream().allMatch(line -> line.kind() == LineKind.ADDED), preview.diff()::toString);
      assertEquals(List.of(first, second), preview.diff().stream().map(line -> line.text().strip()).toList());
   }

   @Then("^« customer.id » vaut « ([^»]+) » avec l'origine « ([^»]+) »$")
   public void theCustomerIdIsWithTheOrigin(String value, String origin) {
      ValueProvenance traced = review.items().stream()
            .filter(item -> item.key().operation().equals(CustomerContracts.CREATE_CUSTOMER))
            .flatMap(item -> item.values().stream())
            .filter(candidate -> candidate.path().equals("request.body.customer.id")).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur de customer.id : " + review.items()));
      assertEquals("\"" + value + "\"", traced.value());
      assertEquals(origin, traced.origin());
   }

   @Then("^la promotion de « ([^»]+) » de « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")
   public void thePromotionIsRefused(String value, String field) {
      refusedPromotion(CLAIRE_TEAM, field, value);
   }

   @Then("^la promotion de « ([^»]+) » de « ([^»]+) » par « ([^»]+) » est refusée sans qu'aucune PR ne soit préparée$")
   public void thePromotionByAnotherTeamIsRefused(String value, String field, String teamSpace) {
      refusedPromotion(new TeamSpaceId(teamSpace), field, value);
   }

   private void refusedPromotion(TeamSpaceId teamSpaceId, String field, String value) {
      attempt(() -> previewChange
            .handle(new PreviewTeamFolderChange(teamSpaceId, new MemoryPromotion(field, value), CLAIRE)));
      attempt(() -> openPullRequest.handle(new OpenTeamFolderPullRequest(teamSpaceId, new MemoryPromotion(field, value),
            CLAIRE, RepositoryBranch.of(Forge.GITHUB, repositories.get(teamSpaceId), "main"))));
      assertEquals(2, refusals.size(), refusals::toString);
      refusals.forEach(refusal -> assertInstanceOf(LearnedValueNotFound.class, refusal));
      assertEquals(List.of(), forge.opened());
   }

   private void correct(String field, String value) {
      remember
            .handle(new RememberCorrection(CLAIRE_TEAM, nextProposal(), "request.body." + field, value, CLAIRE.name()));
   }

   private String nextProposal() {
      correctedProposals++;
      return "proposal-" + correctedProposals;
   }

   private <T> T attempt(Supplier<T> action) {
      try {
         return action.get();
      } catch (RuntimeException refusal) {
         refusals.add(refusal);
         return null;
      }
   }
}
