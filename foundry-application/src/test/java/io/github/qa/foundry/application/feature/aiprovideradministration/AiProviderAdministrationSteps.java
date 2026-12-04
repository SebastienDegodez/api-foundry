package io.github.qa.foundry.application.feature.aiprovideradministration;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.query.AiEngines;
import io.github.qa.foundry.application.design.query.AiProviders;
import io.github.qa.foundry.application.design.query.AiUsage;
import io.github.qa.foundry.application.design.query.ListAiEngines;
import io.github.qa.foundry.application.design.query.ListAiEnginesHandler;
import io.github.qa.foundry.application.design.query.ListAiProviders;
import io.github.qa.foundry.application.design.query.ListAiProvidersHandler;
import io.github.qa.foundry.application.design.query.ListAiUsage;
import io.github.qa.foundry.application.design.query.ListAiUsageHandler;
import io.github.qa.foundry.application.design.query.ProviderCalls;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.aigapfilling.AiContracts;
import io.github.qa.foundry.application.feature.aigapfilling.InMemoryTeamAiChoices;
import io.github.qa.foundry.application.feature.aigapfilling.SimulatedAiEngine;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Duration;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;

/**
 * Bindings of ai-provider-administration.feature: the instance enables Copilot
 * CLI for every team space and the OpenAI-compatible endpoint for payments-team
 * only, both simulated at the AiEngine port (SimulatedAiEngine); each team
 * space names its AI in an in-memory team folder; Nadia reads the providers
 * (ListAiProviders) and the usage of the last thirty days (ListAiUsage) from an
 * in-memory journal; a member reads the engines of their space (ListAiEngines)
 * and generates through GenerateExamples. Scenario names start with their
 * number (S1_…S6_).
 */
public class AiProviderAdministrationSteps {
   private static final String PROPOSAL = "ai-provider-administration-1";
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");
   private static final String PRICE = "request.body.price";

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamAiChoices aiChoices = new InMemoryTeamAiChoices();
   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryAiUsageJournal journal = new InMemoryAiUsageJournal();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final RetrieveAiChoiceHandler retrieveAiChoice = new RetrieveAiChoiceHandler(aiChoices);
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> "",
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource(),
         retrieveAiChoice, engine, journal);
   private final ListAiEnginesHandler listAiEngines = new ListAiEnginesHandler(engine, retrieveAiChoice);

   private RestContract contract;
   private TeamSpaceId teamSpace;
   private AiProviders providers;
   private AiEngines engines;
   private ProposalReview review;
   private AiUsage usage;

   @Given("^l'instance active Copilot CLI avec le modèle « ([^»]+) » pour tous les espaces$")
   public void theInstanceEnablesCopilotCliForEverySpace(String model) {
      engine.enable(new AiProvider("copilot-cli"), model, EnabledSpaces.every());
   }

   @Given("^l'instance active l'endpoint compatible OpenAI avec le modèle « ([^»]+) » pour ([a-z-]+) seulement$")
   public void theInstanceEnablesTheOpenAiEndpointForOneSpace(String model, String space) {
      engine.enable(new AiProvider("openai"), model, EnabledSpaces.only(List.of(new TeamSpaceId(space))));
   }

   @Given("^l'API Pastry 2.0 dont le « price » de « ([^»]+) » n'a ni exemple, ni maximum, ni dictionnaire$")
   public void apiPastryWhosePriceHasNoExampleNoMaximumNoDictionary(String operation) {
      AiContracts.operation(operation);
      contract = AiContracts.pastryWithAPriceWithoutMaximum();
      contractReader.prepare(AiContracts.document(contract).name(), contract);
   }

   @Given("^chaque fournisseur propose ([\\d.]+) pour « ([^»]+) »$")
   public void everyProviderProposes(String value, String field) {
      engine.proposes(field, value);
   }

   @Given("^l'espace ([a-z-]+) a la graine (\\d+) et choisit l'IA « ([^»]+) »$")
   public void theSpaceChoosesTheAi(String space, String seed, String provider) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
      aiChoices.choose(teamSpace, new AiProvider(provider));
   }

   @Given("^le fournisseur « ([^»]+) » ne répond pas$")
   public void theProviderDoesNotAnswer(String provider) {
      engine.silences(new AiProvider(provider));
   }

   @Given("^le journal de ([a-z-]+) ne peut rien garder$")
   public void theJournalOfTheSpaceKeepsNothing(String space) {
      journal.refuses(new TeamSpaceId(space));
   }

   @When("Nadia consulte les fournisseurs IA")
   public void nadiaReadsTheProviders() {
      providers = new ListAiProvidersHandler(engine).handle(new ListAiProviders());
   }

   @When("^un membre de ([a-z-]+) génère les exemples de son espace$")
   public void aMemberGenerates(String space) {
      teamSpace = new TeamSpaceId(space);
      generateExamples.handle(new GenerateExamples(PROPOSAL, teamSpace, AiContracts.document(contract)));
      review = new RetrieveProposalHandler(proposals).handle(new RetrieveProposal(new ProposalId(PROPOSAL), teamSpace));
   }

   @When("^un membre de ([a-z-]+) ouvre les moteurs$")
   public void aMemberOpensTheEngines(String space) {
      engines = listAiEngines.handle(new ListAiEngines(new TeamSpaceId(space)));
   }

   @When("Nadia consulte l'usage des 30 derniers jours")
   public void nadiaReadsTheUsage() {
      usage = new ListAiUsageHandler(journal)
            .handle(new ListAiUsage(InMemoryAiUsageJournal.START.minus(Duration.ofDays(30))));
   }

   @Then("^« ([^»]+) » est activé pour tous les espaces$")
   public void theProviderIsEnabledForEverySpace(String provider) {
      assertTrue(enabled(provider).spaces().isEvery(), provider + " : " + enabled(provider).spaces().named());
   }

   @Then("^« ([^»]+) » est activé pour « ([^»]+) » seulement$")
   public void theProviderIsEnabledForOneSpaceOnly(String provider, String space) {
      EnabledSpaces spaces = enabled(provider).spaces();
      assertFalse(spaces.isEvery(), provider + " est activé pour tous les espaces");
      assertEquals(List.of(new TeamSpaceId(space)), spaces.named());
   }

   @Then("^un membre de ([a-z-]+) peut choisir « ([^»]+) »$")
   public void aMemberMayChoose(String space, String provider) {
      aMemberOpensTheEngines(space);
      assertTrue(offered().contains(provider), space + " : " + offered());
   }

   @Then("aucun fournisseur IA n'est appelé")
   public void noProviderIsCalled() {
      assertEquals(List.of(), engine.questions());
   }

   @Then("^la génération reste complète : « price » = ([\\d.]+), d'origine « ([^»]+) »$")
   public void theGenerationStaysComplete(String value, String origin) {
      ValueProvenance price = review.items().stream()
            .filter(item -> item.key().operation().equals(AiContracts.CREATE_PASTRY))
            .flatMap(item -> item.values().stream()).filter(traced -> traced.path().equals(PRICE)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + PRICE + " : " + review.items()));
      assertEquals(value, price.value());
      assertEquals(origin, price.origin());
   }

   @Then("^([a-z-]+) ne voit aucun moteur choisi$")
   public void theSpaceSeesNoChosenEngine(String space) {
      aMemberOpensTheEngines(space);
      assertEquals(Optional.empty(), engines.chosen());
   }

   @Then("^il voit les moteurs « ([^»]+) »$")
   public void heSeesTheEngines(String expected) {
      assertEquals(Arrays.asList(expected.split(", ")), offered());
   }

   @Then("^l'usage compte (\\d+) appels? pour « ([^»]+) »$")
   public void theUsageCountsTheCalls(long calls, String provider) {
      assertEquals(List.of(new ProviderCalls(new AiProvider(provider), calls)), usage.providers());
   }

   @Then("^le dernier appel est celui de ([a-z-]+), au modèle « ([^»]+) », au skill « ([^»]+) », au score « ([^»]+) »$")
   public void theLatestCallIs(String space, String model, String skill, String score) {
      AiCallEntry latest = latest();
      assertEquals(new TeamSpaceId(space), latest.teamSpaceId());
      assertEquals(model, latest.call().model());
      assertEquals(skill, latest.call().skill());
      assertEquals(score, latest.call().score().text());
   }

   @Then("^l'entrée de cet appel est « ([^»]+) », sans aucune valeur$")
   public void theInputOfThatCallIs(String input) {
      assertEquals(input, latest().call().input());
      assertFalse(latest().call().input().contains("12.50"), latest().call().input());
   }

   @Then("^le journal de ([a-z-]+) ne tient aucun appel$")
   public void theJournalOfTheSpaceHoldsNoCall(String space) {
      assertEquals(List.of(), journal.calls(new TeamSpaceId(space)));
      assertTrue(usage.latest().stream().noneMatch(entry -> entry.teamSpaceId().equals(CLAIMS)));
   }

   private EnabledEngine enabled(String provider) {
      return providers.engines().stream().filter(engine -> engine.provider().identifier().equals(provider)).findFirst()
            .orElseThrow(() -> new AssertionError(provider + " n'est pas activé : " + providers));
   }

   private List<String> offered() {
      return engines.engines().stream().map(engine -> engine.provider().identifier()).toList();
   }

   private AiCallEntry latest() {
      assertFalse(usage.latest().isEmpty(), "aucun appel journalisé");
      return usage.latest().get(0);
   }
}
