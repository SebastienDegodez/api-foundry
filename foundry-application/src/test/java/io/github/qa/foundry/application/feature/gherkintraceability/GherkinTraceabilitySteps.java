package io.github.qa.foundry.application.feature.gherkintraceability;

import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenarios;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenariosHandler;
import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.design.query.TraceScenarios;
import io.github.qa.foundry.application.design.query.TraceScenariosHandler;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.domain.design.ScenarioLink;
import io.github.qa.foundry.domain.design.ScenarioReference;
import io.github.qa.foundry.domain.design.ScenarioRows;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Map;
import java.util.SequencedMap;
import java.util.Set;

/**
 * Bindings of gherkin-traceability.feature: Claire's team space with an
 * in-memory team folder and mappings file, the scenarios a step names read by
 * an in-memory scenario reader, generating through the
 * GenerateExamplesFromScenarios use case and reading the items in the proposal
 * review (RetrieveProposal) and the links in the scenario coverage
 * (TraceScenarios). Scenario names start with their number (S1_…S5_).
 */
public class GherkinTraceabilitySteps {
   private static final TeamSpaceId CLAIRE_TEAM = new TeamSpaceId("payments-team");
   private static final String PROPOSAL = "gherkin-traceability-1";
   private static final String GHERKIN = "gherkin";
   private static final String OUTSIDE_CONTRACT = "OutsideContract";
   private static final List<String> SEVEN_PASTRIES = List.of("Croissant", "Eclair", "Tarte", "Chou", "Macaron", "Flan",
         "Opera");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryTeamMappings mappings = new InMemoryTeamMappings(CLAIRE_TEAM);
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryScenarioReader scenarioReader = new InMemoryScenarioReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final List<ExampleSet> writtenFiles = new ArrayList<>();
   private final ScenarioLinks scenarioLinks = new ScenarioLinks(new RetrieveGherkinMappingsHandler(mappings),
         scenarioReader);
   private final GenerateExamplesFromScenariosHandler generate = new GenerateExamplesFromScenariosHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, scenarioLinks, (api, examples) -> {
            writtenFiles.add(examples);
            return api.displayName();
         }, new SubmitProposalHandler(proposals::save), new SeededDrawSource());
   private final TraceScenariosHandler trace = new TraceScenariosHandler(contractReader, scenarioLinks);
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final Map<String, FeatureDocument> features = new LinkedHashMap<>();
   private final Set<String> scenarioNames = new LinkedHashSet<>();

   private ProposalReview review;
   private ScenarioCoverage coverage;

   @Given("^l'équipe de Claire a la graine (\\d+)$")
   public void clairesTeamHasTheSeed(String seed) {
      teamFolder.configure(CLAIRE_TEAM, seed);
   }

   @Given("^le contrat Pastry Orders 1.0 avec « lire une pâtisserie » et « commander une pâtisserie », dont la taille suit « ([^»]+) »$")
   public void thePastryOrdersContract(String sizePattern) {
      contractReader.prepare(GherkinContracts.DOCUMENT.name(), GherkinContracts.pastryOrders(sizePattern));
   }

   // S1_Claire relie « Commander un millefeuille » par une référence
   @Given("^le fichier « ([^»]+) » avec le scénario « ([^»]+) »$")
   public void theFeatureWithTheScenario(String feature, String name) {
      scenario(feature, name, List.of(), List.of("Claire consulte le millefeuille"), ScenarioRows.none());
   }

   @Given("^.foundry/mappings.yaml relie la référence « ([^»]+) » à « ([^»]+) »$")
   public void theMappingsLinkTheReference(String reference, String operation) {
      mappings.reference(reference, GherkinContracts.operation(operation));
   }

   @When("^Claire génère depuis (?:le Gherkin|ce scénario)$")
   public void claireGeneratesFromTheGherkin() {
      List<FeatureDocument> documents = List.copyOf(features.values());
      generate.handle(new GenerateExamplesFromScenarios(PROPOSAL, CLAIRE_TEAM, GherkinContracts.DOCUMENT, documents));
      review = retrieveProposal.handle(new RetrieveProposal(new ProposalId(PROPOSAL), CLAIRE_TEAM));
      coverage = trace.handle(new TraceScenarios(CLAIRE_TEAM, GherkinContracts.DOCUMENT, documents));
   }

   @Then("^l'exemple produit pour « ([^»]+) » référence « ([^»]+) »$")
   public void theExampleOfTheOperationReferences(String operation, String reference) {
      assertEquals(reference, scenarioOf(GherkinContracts.operation(operation)).reference());
   }

   /**
    * Foundry changes a repository only through the files of a proposal: none of
    * them may be the feature file. The bytes on disk are compared by
    * GherkinTraceabilityApiIT.S1.
    */
   @Then("^le fichier « ([^»]+) » n'est pas modifié$")
   public void theFeatureFileIsUnchanged(String feature) {
      List<String> proposedPaths = review.files().stream().map(ProposedFile::path).toList();
      assertFalse(proposedPaths.isEmpty(), "aucun fichier proposé");
      assertFalse(proposedPaths.contains(feature), proposedPaths.toString());
      assertEquals(featureText(feature, scenarioNames), features.get(feature).content());
   }

   // S2_Claire déclare une fois un pas que 7 scénarios emploient
   @Given("^le fichier « ([^»]+) » avec 7 scénarios dont le pas est « Claire commande un <pâtisserie> taille S »$")
   public void theFeatureWithSevenScenarios(String feature) {
      SEVEN_PASTRIES.forEach(pastry -> scenario(feature, "Commander un " + pastry, List.of(),
            List.of("Claire commande un " + pastry + " taille S"), ScenarioRows.none()));
   }

   @Given("^.foundry/mappings.yaml relie le motif « ([^»]+) » à « ([^»]+) »$")
   public void theMappingsLinkThePattern(String pattern, String operation) {
      mappings.pattern(pattern, GherkinContracts.operation(operation));
   }

   @Then("^les 7 scénarios sont reliés à « ([^»]+) » par « ([^»]+) »$")
   public void theSevenScenariosAreLinked(String operation, String origin) {
      List<ScenarioLink> links = coverage.links().stream()
            .filter(link -> link.operation().equals(GherkinContracts.operation(operation))
                  && link.origin().text().equals(origin))
            .toList();
      assertEquals(7, links.size(), coverage.toString());
   }

   @Then("^chaque exemple reprend « name » et « size » du pas, avec l'origine « gherkin » de son scénario$")
   public void eachExampleTakesTheStepParameters() {
      SEVEN_PASTRIES.forEach(pastry -> {
         ProposalReview.Item item = item(GherkinContracts.ORDER_PASTRY, "commander-un-" + pastry.toLowerCase());
         String origin = GHERKIN + " features/order-flow.feature#commander-un-" + pastry.toLowerCase();
         assertEquals(new ValueProvenance("request.body.name", "\"" + pastry + "\"", origin),
               value(item, "request.body.name"));
         assertEquals(new ValueProvenance("request.body.size", "\"S\"", origin), value(item, "request.body.size"));
      });
   }

   // S3_Le tag de Claire prime sur le motif
   @Given("^le fichier « ([^»]+) » avec le scénario « ([^»]+) » tagué « ([^»]+) » dont le pas est « ([^»]+) »$")
   public void theFeatureWithTheTaggedScenario(String feature, String name, String tag, String step) {
      scenario(feature, name, List.of(tag), List.of(step), ScenarioRows.none());
   }

   @Then("^« ([^»]+) » est relié à « ([^»]+) » par « ([^»]+) »$")
   public void theScenarioIsLinkedBy(String reference, String operation, String origin) {
      ScenarioLink link = coverage.links().stream()
            .filter(candidate -> candidate.scenario().reference().text().equals(reference)).findFirst()
            .orElseThrow(() -> new AssertionError("aucun lien pour " + reference + " : " + coverage));
      assertEquals(GherkinContracts.operation(operation), link.operation());
      assertEquals(origin, link.origin().text());
   }

   @Then("^l'exemple produit pour « ([^»]+) » affiche le lien « ([^»]+) »$")
   public void theExampleShowsTheLink(String operation, String link) {
      assertEquals(link, scenarioOf(GherkinContracts.operation(operation)).link());
   }

   // S4_Chaque ligne d'Examples donne un exemple
   @Given("^le fichier « ([^»]+) » avec le Scenario Outline « ([^»]+) » et ses lignes :$")
   public void theFeatureWithTheOutline(String feature, String name, DataTable rows) {
      scenario(feature, name, List.of(), List.of("Claire commande un <name> taille <size>"),
            new ScenarioRows(rows.asMaps().stream().<SequencedMap<String, String>>map(LinkedHashMap::new).toList()));
   }

   @Then("^(\\d+) exemples d'origine « gherkin » sont valides, pour « ([^»]+) » et « ([^»]+) »$")
   public void validExamplesOfTheRows(int count, String first, String second) {
      List<ProposalReview.Item> valid = review.items().stream()
            .filter(item -> GHERKIN.equals(item.technique()) && item.notes().isEmpty()).toList();
      assertEquals(count, valid.size(), review.items().toString());
      assertEquals(List.of(first, second), valid.stream().map(GherkinTraceabilitySteps::row).toList());
   }

   @Then("^la ligne « ([^»]+) » donne un exemple marqué invalide sur « ([^»]+) », jamais nominal$")
   public void theRowOutsideTheContractIsMarkedInvalid(String row, String path) {
      ProposalReview.Item invalid = review.items().stream().filter(item -> row.equals(row(item))).findFirst()
            .orElseThrow(() -> new AssertionError("aucun exemple pour " + row + " : " + review.items()));
      assertEquals(GHERKIN, invalid.technique());
      assertEquals(List.of(new ItemNote(path, OUTSIDE_CONTRACT)), invalid.notes());
   }

   @Then("seuls les exemples valides sont écrits dans le fichier")
   public void onlyTheValidExamplesAreWritten() {
      assertEquals(List.of("commander-une-patisserie-1", "commander-une-patisserie-2"),
            writtenFiles.getLast().stream().map(Example::name).toList());
   }

   // S5_Une référence orpheline et un scénario non couvert
   @Given("^le fichier « ([^»]+) » avec les scénarios « ([^»]+) » et « ([^»]+) »$")
   public void theFeatureWithTwoScenarios(String feature, String first, String second) {
      scenario(feature, first, List.of(), List.of("Claire annule sa commande"), ScenarioRows.none());
      scenario(feature, second, List.of(), List.of("Claire suit sa livraison"), ScenarioRows.none());
   }

   @Then("aucun exemple n'est produit")
   public void noExampleIsProduced() {
      assertEquals(List.of(), review.items());
   }

   @Then("^le rapport liste la référence orpheline « ([^»]+) »$")
   public void theReportListsTheOrphanReference(String reference) {
      assertEquals(List.of(ScenarioReference.parse(reference)), coverage.orphanReferences());
   }

   @Then("^le rapport liste les scénarios non couverts « ([^»]+) » et « ([^»]+) »$")
   public void theReportListsTheUncoveredScenarios(String first, String second) {
      assertEquals(List.of(ScenarioReference.parse(first), ScenarioReference.parse(second)),
            coverage.uncoveredScenarios());
   }

   // The coverage of the proposal counts them among the scenarios read (E5.2)
   @Then("^la proposition signale les scénarios non couverts « ([^»]+) » et « ([^»]+) »$")
   public void theProposalReportsTheUncoveredScenarios(String first, String second) {
      assertEquals(List.of(new ProposalNote("UncoveredScenario", List.of(first)),
            new ProposalNote("UncoveredScenario", List.of(second))), review.notes());
   }

   private void scenario(String feature, String name, List<String> tags, List<String> steps, ScenarioRows rows) {
      scenarioReader.prepare(feature, Scenario.of(feature, name, tags, steps, rows));
      scenarioNames.add(name);
      features.put(feature, new FeatureDocument(feature, featureText(feature, scenarioNames)));
   }

   private static String featureText(String feature, Set<String> names) {
      return "Feature: " + feature + "\n"
            + String.join("\n", names.stream().map(name -> "  Scenario: " + name).toList());
   }

   private ScenarioProvenance scenarioOf(OperationKey operation) {
      return review.items().stream().filter(item -> item.key().operation().equals(operation)).findFirst()
            .flatMap(ProposalReview.Item::scenario).orElseThrow(() -> new AssertionError(
                  "aucun exemple de scénario pour " + operation.value() + " : " + review.items()));
   }

   private ProposalReview.Item item(OperationKey operation, String name) {
      return review.items().stream()
            .filter(item -> item.key().operation().equals(operation) && item.key().itemName().value().equals(name))
            .findFirst().orElseThrow(() -> new AssertionError("aucun exemple " + name + " : " + review.items()));
   }

   private static ValueProvenance value(ProposalReview.Item item, String path) {
      return item.values().stream().filter(value -> value.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + item.values()));
   }

   /** The request body's name and size of an item, written « name, size ». */
   private static String row(ProposalReview.Item item) {
      return unquoted(value(item, "request.body.name").value()) + ", "
            + unquoted(value(item, "request.body.size").value());
   }

   private static String unquoted(String json) {
      assertTrue(json.startsWith("\"") && json.endsWith("\""), json);
      return json.substring(1, json.length() - 1);
   }
}
