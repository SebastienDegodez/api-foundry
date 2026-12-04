package io.github.qa.foundry.application.feature.aigapfilling;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.aiprovideradministration.InMemoryAiUsageJournal;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview;
import io.github.qa.foundry.application.proposal.query.PreviewDelivery;
import io.github.qa.foundry.application.proposal.query.PreviewDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAiChoiceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Bindings of ai-gap-filling.feature: Karim's team space with an in-memory team
 * folder and AI choice, generating through the GenerateExamples use case with
 * the AI simulated at its port (SimulatedAiEngine), reading each example's
 * values and origins in the proposal review (RetrieveProposal) and the files
 * that would leave in the delivery preview (PreviewDelivery). The examples file
 * writer lists, per example, its operation and name, so that a scenario sees
 * which file holds which example. Scenario names start with their number
 * (S1_…S3_).
 */
public class AiGapFillingSteps {
   private static final String PROPOSAL = "ai-gap-filling-1";

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamAiChoices aiChoices = new InMemoryTeamAiChoices();
   private final SimulatedAiEngine engine = new SimulatedAiEngine();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, AiGapFillingSteps::listed,
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource(),
         new RetrieveAiChoiceHandler(aiChoices), engine, new InMemoryAiUsageJournal());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final PreviewDeliveryHandler previewDelivery = new PreviewDeliveryHandler(proposals,
         DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()));

   private TeamSpaceId teamSpace;
   private RestContract contract;
   private ProposalReview review;
   private DeliveryPreview preview;

   @Given("^l'espace ([a-z-]+) a la graine (\\d+) et autorise l'IA « ([^»]+) »$")
   public void theSpaceHasTheSeedAndAllowsTheAi(String space, String seed, String provider) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
      aiChoices.choose(teamSpace, new AiProvider(provider));
   }

   @Given("^l'espace ([a-z-]+) a la graine (\\d+) sans IA$")
   public void theSpaceHasTheSeedWithoutAi(String space, String seed) {
      teamSpace = new TeamSpaceId(space);
      teamFolder.configure(teamSpace, seed);
   }

   @Given("^l'instance active Copilot CLI avec le modèle « ([^»]+) »$")
   public void theInstanceEnablesCopilotCliWithTheModel(String model) {
      engine.enable(new AiProvider("copilot-cli"), model);
   }

   @Given("^l'API Pastry 2.0 où « ([^»]+) » envoie un « price » sans exemple, sans maximum ni dictionnaire$")
   public void apiPastryWhosePriceHasNoExampleNoMaximumNoDictionary(String operation) {
      AiContracts.operation(operation);
      contract = AiContracts.pastryWithAPriceWithoutMaximum();
      contractReader.prepare(AiContracts.document(contract).name(), contract);
   }

   @Given("^l'IA propose ([\\d.]+) pour « ([^»]+) »$")
   public void theAiProposesTheValueFor(String value, String field) {
      engine.proposes(field, value);
   }

   @When("Karim génère les exemples de son espace")
   public void karimGenerates() {
      generateExamples.handle(new GenerateExamples(PROPOSAL, teamSpace, AiContracts.document(contract)));
      review = retrieveProposal.handle(new RetrieveProposal(new ProposalId(PROPOSAL), teamSpace));
   }

   @When("Karim prévisualise la livraison")
   public void karimPreviews() {
      preview = previewDelivery.handle(new PreviewDelivery(new ProposalId(PROPOSAL), teamSpace));
   }

   @Then("^l'exemple de « ([^»]+) » envoie « ([^»]+) » = ([\\d.]+)$")
   public void theExampleSendsTheValue(String operation, String field, String value) {
      assertEquals(value, value(AiContracts.operation(operation), field).value());
   }

   @Then("^l'origine de « ([^»]+) » est « IA » avec le fournisseur « ([^»]+) » et le modèle « ([^»]+) »$")
   public void theOriginIsTheAiWithItsProviderAndModel(String field, String provider, String model) {
      assertEquals("ai " + provider + " " + model, value(AiContracts.CREATE_PASTRY, field).origin());
   }

   @Then("^l'exemple de « ([^»]+) » est dans le fichier « ([^»]+) »$")
   public void theExampleIsInTheFile(String operation, String path) {
      String example = AiContracts.operation(operation).value() + " nominal";
      assertTrue(lines(path).contains("+" + example), path + " : " + lines(path));
      preview.files().stream().filter(file -> !file.path().equals(path)).forEach(
            other -> assertTrue(!lines(other.path()).contains("+" + example), other.path() + " le tient aussi"));
   }

   @Then("^le fichier « ([^»]+) » porte la mention « ([^»]+) »$")
   public void theFileCarriesTheMention(String path, String mention) {
      assertEquals("+# " + mention, lines(path).get(0));
   }

   @Then("aucun appel IA n'est fait")
   public void noAiCallIsMade() {
      assertEquals(List.of(), engine.questions());
   }

   @Then("^la génération est complète, l'exemple de « ([^»]+) » envoyant « ([^»]+) » = ([\\d.]+)$")
   public void theGenerationIsCompleteWithTheValue(String operation, String field, String value) {
      assertEquals(List.of("request.body.name", "request.body.price"), review.items().stream()
            .flatMap(item -> item.values().stream()).map(ValueProvenance::path).sorted().toList());
      theExampleSendsTheValue(operation, field, value);
   }

   @Then("^l'origine du « ([^»]+) » envoyé cite « ([^»]+) »$")
   public void theOriginOfTheFieldCites(String field, String origin) {
      assertEquals(origin, value(AiContracts.CREATE_PASTRY, field).origin());
   }

   /**
    * An examples file as the test writer writes it: one line per example, its
    * operation and its name.
    */
   private static String listed(io.github.qa.foundry.domain.shared.ApiIdentity api, ExampleSet examples) {
      return examples.stream().map(example -> example.operation().value() + " " + example.name())
            .collect(Collectors.joining("\n"));
   }

   private List<String> lines(String path) {
      return preview.files().stream().filter(file -> file.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucun fichier " + path + " : "
                  + preview.files().stream().map(DeliveryPreview.FilePreview::path).toList()))
            .diff().stream().map(line -> (line.kind() == DeliveryPreview.LineKind.ADDED ? "+" : " ") + line.text())
            .toList();
   }

   private ValueProvenance value(OperationKey operation, String field) {
      String path = "request.body." + field;
      return review.items().stream().filter(item -> item.key().operation().equals(operation))
            .flatMap(item -> item.values().stream()).filter(traced -> traced.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + review.items()));
   }
}
