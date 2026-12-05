package io.github.qa.foundry.application.feature.resourcelifecycle;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ReportTransitionCoverage;
import io.github.qa.foundry.application.design.api.ReportTransitionCoverageHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.TransitionCoverage;
import io.github.qa.foundry.application.design.api.TransitionCoverage.MissingTransition;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalog;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalogHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.scenarioworkflows.ClaireFeatures;
import io.github.qa.foundry.application.feature.scenarioworkflows.ClaireLinks;
import io.github.qa.foundry.application.feature.scenarioworkflows.ClaireMappings;
import io.github.qa.foundry.application.feature.scenarioworkflows.FlatWorkflowDocuments;
import io.github.qa.foundry.application.feature.scenarioworkflows.OrderApiWorkflowContract;
import io.github.qa.foundry.application.feature.scenarioworkflows.PaymentsTraffic;
import io.github.qa.foundry.application.feature.scenarioworkflows.PreparedWorkflowContracts;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Bindings of resource-lifecycle.feature: the generation enters through
 * {@code GenerateExamples} with the catalogue Foundry loads at start-up, the
 * workflows through Test design's {@code ComposeScenarioWorkflows} and the
 * coverage through {@code ReportTransitionCoverage}, wired as the composition
 * root wires them. Order API 2.0 is in-memory, in the shapes the contract
 * reader of a generation ({@link OrderLifecycleContract}) and the
 * {@code WorkflowContracts} gateway ({@link OrderApiWorkflowContract}) answer;
 * Claire's declared transitions are {@link ClaireTransitions}. The
 * swagger-parser readers, the file-system reader of {@code transitions.yaml}
 * and the YAML writer are proven by the foundry-infrastructure and foundry-app
 * tests. Scenario names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ResourceLifecycleSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-53");
   private static final String CONTRACT_FILE = "order-api-2.0.yaml";
   private static final ContractDocument CONTRACT = new ContractDocument(CONTRACT_FILE, "openapi: 3.0.3");
   private static final Map<String, Technique> TECHNIQUES = Map.of("transitions d'états", Technique.STATE_TRANSITIONS);
   private static final Map<String, List<String>> PATHS = Map.of("créer, payer, expédier",
         List.of("createOrder", "payOrder", "shipOrder"));
   private static final String STATE_TRANSITIONS = "state-transitions";
   private static final Pattern STATUS_CRITERION = Pattern.compile("\\$response\\.body#/status == '([^']+)'");

   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final OrderLifecycleContract lifecycle = new OrderLifecycleContract();
   private final ClaireLinks links = new ClaireLinks(PAYMENTS_TEAM);
   private final ClaireTransitions transitions = new ClaireTransitions(PAYMENTS_TEAM);
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final PaymentsTraffic traffic = new PaymentsTraffic();

   private ExampleSet written;
   private ScenarioWorkflows composed;
   private TransitionCoverage coverage;
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();

   public ResourceLifecycleSteps() {
      contractReader.prepare(CONTRACT_FILE, ContractMother
            .restContract(ApiIdentity.of("Order API", "2.0").displayName(), List.of(new OperationKey("POST /orders"))));
   }

   @Given("le contrat Order API 2.0 de l'équipe de Claire, avec ses opérations, leurs exemples nommés et leurs links :")
   public void orderApi(DataTable operations) {
      operations.asMaps().forEach(row -> {
         orderApi.operation(row.get("opération"), row.get("operationId"), Integer.parseInt(row.get("succès")),
               List.of(row.get("exemples").strip()), row.get("links") == null ? "" : row.get("links"));
         lifecycle.operation(row.get("opération"), row.get("succès"));
      });
   }

   @Given("^l'équipe de Claire a désactivé l'algorithme « ([^»]+) »$")
   public void claireSwitchedOff(String algorithm) {
      teamFolder.switchOff(PAYMENTS_TEAM, algorithm.strip());
   }

   @Then("aucun workflow du cycle de vie n'est construit")
   public void noLifecycleWorkflow() {
      assertEquals(List.of(), lifecycleWorkflows());
   }

   @Given("^les exemples suivent la commande ([^ ]+), chacun à son statut :$")
   public void examplesFollowTheOrder(String order, DataTable statuses) {
      statuses.asMaps().forEach(row -> {
         String identifier = operationOf(row.get("exemple"));
         if (!identifier.equals("createOrder")) {
            orderApi.parameter(identifier, row.get("exemple"), "orderId", order);
         }
         orderApi.body(identifier, row.get("exemple"), "/id", order);
         orderApi.body(identifier, row.get("exemple"), "/status", row.get("statut"));
      });
   }

   @Given("^le statut d'une commande est l'un de (.+)$")
   public void statuses(String values) {
      List<String> statuses = Arrays.stream(values.split(",")).map(String::strip).toList();
      List.of("createOrder", "payOrder", "shipOrder", "getOrder")
            .forEach(identifier -> orderApi.enumerate(identifier, "status", statuses));
      lifecycle.statuses(statuses);
   }

   @Given("^le dictionnaire de l'équipe de Claire déclare les transitions de « ([^»]+) » :$")
   public void declaredTransitions(String field, DataTable declared) {
      declared.asMaps().forEach(row -> transitions.declare(field, row.get("de"), row.get("vers")));
   }

   @When("^Claire génère les exemples d'Order API 2.0 avec la technique « ([^»]+) »$")
   public void claireGenerates(String technique) {
      Technique selected = TECHNIQUES.get(technique);
      assertNotNull(selected, "technique connue des scénarios : " + technique);
      teamFolder.configure(PAYMENTS_TEAM, "4211");
      new GenerateExamplesHandler(new RetrieveGenerationSettingsHandler(teamFolder), document -> lifecycle.contract(),
            (api, examples) -> {
               written = examples;
               return "APIExamples of " + api.displayName();
            }, new SubmitProposalHandler(proposals::save),
            new LoadAlgorithmCatalogHandler(List::of).handle(new LoadAlgorithmCatalog()), new SeededDrawSource())
            .handle(new GenerateExamples(PROPOSAL.value(), PAYMENTS_TEAM, CONTRACT, List.of(selected)));
   }

   @Then("^(\\d+) exemples sont produits pour « ([^»]+) », un par état :$")
   public void examplesPerState(int count, String operation, DataTable states) {
      assertNotNull(written, "le fichier d'exemples est écrit");
      List<String> produced = written.stream().filter(example -> example.operation().value().equals(operation))
            .map(ResourceLifecycleSteps::status).toList();
      assertEquals(count, written.stream().toList().size(), "exemples produits : " + produced);
      assertEquals(states.asList().subList(1, states.asList().size()), produced);
   }

   @Then("^chaque exemple produit cite « ([^»]+) »$")
   public void eachExampleCites(String algorithm) {
      ProposalReview review = new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(PROPOSAL, PAYMENTS_TEAM));
      assertEquals(written.stream().toList().size(), review.items().size());
      review.items().forEach(
            item -> assertEquals(Optional.of(algorithmRef(algorithm)), item.algorithm(), item.key().toString()));
      review.items().forEach(item -> assertEquals(STATE_TRANSITIONS, item.technique(), item.key().toString()));
   }

   @When("Claire construit les workflows d'Order API 2.0")
   public void claireBuildsTheWorkflows() {
      ClaireFeatures noFeature = new ClaireFeatures();
      composed = new ComposeScenarioWorkflowsHandler(
            new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), contractReader),
            noFeature, new RetrieveGherkinMappingsHandler(new ClaireMappings(PAYMENTS_TEAM)),
            new PreparedWorkflowContracts(orderApi::contract), new FlatWorkflowDocuments(),
            new RetrieveTeamLinksHandler(links), new ListObservedExchangesHandler(traffic, traffic, traffic),
            new RetrieveDisabledAlgorithmsHandler(teamFolder))
            .handle(new ComposeScenarioWorkflows(PAYMENTS_TEAM, CONTRACT, List.of()));
   }

   @Then("^un workflow décrit le chemin « ([^»]+) » :$")
   public void aWorkflowDescribesThePath(String path, DataTable steps) {
      ScenarioWorkflowView workflow = lifecycleWorkflow(path);
      assertEquals(steps.asLists().subList(1, steps.asLists().size()), workflow.steps().stream()
            .map(step -> List.of(step.stepId(), step.operation(), state(step.criteria()))).toList());
   }

   @Then("ce workflow est construit depuis les transitions d'états")
   public void builtFromStateTransitions() {
      assertEquals(List.of(STATE_TRANSITIONS),
            lifecycleWorkflows().stream().map(ScenarioWorkflowView::builtFrom).distinct().toList());
   }

   @Then("^le seul workflow du cycle de vie décrit le chemin « ([^»]+) »$")
   public void theOnlyLifecycleWorkflow(String path) {
      assertEquals(1, lifecycleWorkflows().size(), "workflows du cycle de vie : " + lifecycleWorkflows());
      lifecycleWorkflow(path);
   }

   @When("Claire consulte la couverture des transitions d'Order API 2.0")
   public void claireReadsTheCoverage() {
      coverage = new ReportTransitionCoverageHandler(new PreparedWorkflowContracts(orderApi::contract),
            new RetrieveTeamLinksHandler(links), new RetrieveTeamTransitionsHandler(transitions),
            new RetrieveDisabledAlgorithmsHandler(teamFolder))
            .handle(new ReportTransitionCoverage(PAYMENTS_TEAM, CONTRACT));
   }

   @Then("^la couverture des transitions affiche (\\d+) sur (\\d+)$")
   public void theCoverageShows(int covered, int possible) {
      assertEquals(List.of(covered, possible), List.of(coverage.covered(), coverage.possible()), coverage.toString());
   }

   @Then("^la transition « ([^ ]+) → ([^»]+) » de « ([^»]+) » est nommée non couverte$")
   public void theMissingTransitionIsNamed(String from, String to, String field) {
      assertEquals(List.of(new MissingTransition(field, from, to)), coverage.missing());
   }

   @Then("aucune transition n'est nommée non couverte")
   public void noMissingTransition() {
      assertEquals(List.of(), coverage.missing());
   }

   private List<ScenarioWorkflowView> lifecycleWorkflows() {
      assertNotNull(composed, "les workflows sont construits");
      return composed.workflows().stream().filter(workflow -> STATE_TRANSITIONS.equals(workflow.builtFrom())).toList();
   }

   /** The built lifecycle workflow whose steps are the operations of the path. */
   private ScenarioWorkflowView lifecycleWorkflow(String path) {
      List<String> operations = PATHS.get(path);
      assertNotNull(operations, "chemin connu des scénarios : " + path);
      return lifecycleWorkflows().stream().filter(ScenarioWorkflowView::built)
            .filter(workflow -> workflow.steps().stream().map(step -> step.stepId()).toList().equals(operations))
            .findFirst().orElseThrow(() -> new AssertionError(
                  "aucun workflow construit pour « " + path + " » parmi " + composed.workflows()));
   }

   private static String state(List<String> criteria) {
      return criteria.stream().map(STATUS_CRITERION::matcher).filter(Matcher::matches).map(match -> match.group(1))
            .findFirst().orElse("");
   }

   private static String operationOf(String example) {
      return switch (example) {
         case "commande-creee" -> "createOrder";
         case "commande-payee" -> "payOrder";
         case "commande-expediee" -> "shipOrder";
         default -> "getOrder";
      };
   }

   private static String status(Example example) {
      Matcher matcher = Pattern.compile("\"status\":\"([^\"]+)\"").matcher(
            example.response().payload().flatMap(payload -> payload.body()).map(ExampleValue::json).orElse(""));
      return matcher.find() ? matcher.group(1) : "";
   }

   private static AlgorithmRef algorithmRef(String text) {
      int separator = text.lastIndexOf(" v");
      return new AlgorithmRef(text.substring(0, separator), Integer.parseInt(text.substring(separator + 2)));
   }
}
