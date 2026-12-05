package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepInputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepOutputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.WorkflowStepView;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.contract.api.ProposeContractLinksHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.DeducedLinkView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.LinkParameterView;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.proposal.query.ContractLinksFile;
import io.github.qa.foundry.application.proposal.query.ContractLinksOutdated;
import io.github.qa.foundry.application.proposal.query.ContractLinksPreview;
import io.github.qa.foundry.application.proposal.query.DownloadContractLinks;
import io.github.qa.foundry.application.proposal.query.DownloadContractLinksHandler;
import io.github.qa.foundry.application.proposal.query.DownloadScenarioWorkflow;
import io.github.qa.foundry.application.proposal.query.DownloadScenarioWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewScenarioWorkflows;
import io.github.qa.foundry.application.proposal.query.PreviewScenarioWorkflowsHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowFile;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowOutdated;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.LinkAddition;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ScenarioReference;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.function.Supplier;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of scenario-workflows.feature: the scenarios enter through Test
 * design's {@code ComposeScenarioWorkflows} and Proposal and decision's
 * {@code PreviewScenarioWorkflows} and {@code DownloadScenarioWorkflow}, wired
 * as the composition root wires them. Claire's feature files, her team's
 * mappings and Order API 1.3 are in-memory doubles ({@link ClaireFeatures},
 * {@link ClaireMappings}, {@link OrderApiWorkflowContract}); Microcks, for the
 * API ownership rule, is the in-memory {@link CorrectionSources}; the document
 * is written by {@link FlatWorkflowDocuments}, one line per scalar; the format
 * checks pass ({@link ScriptedDeliveryChecks}). The swagger-parser reader, the
 * YAML writer and the Arazzo schema check are proven by the
 * foundry-infrastructure tests and the walking skeleton. Scenario names start
 * with their number (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"}
 * runs one scenario.
 */
public class ScenarioWorkflowsSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId ORDERS_TEAM = new TeamSpaceId("orders-team");
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final String CONTRACT_FILE = "order-api-1.3.yaml";
   private static final ContractDocument CONTRACT = new ContractDocument(CONTRACT_FILE, "openapi: 3.0.3");
   private static final String ARAZZO_CHECK = "arazzo-1.1";

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final ClaireFeatures features = new ClaireFeatures();
   private final ClaireMappings mappings = new ClaireMappings(PAYMENTS_TEAM);
   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final ClaireLinks links = new ClaireLinks(PAYMENTS_TEAM);
   private final PaymentsTraffic traffic = new PaymentsTraffic();
   private final ComposeScenarioWorkflowsHandler compose = new ComposeScenarioWorkflowsHandler(
         new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), contractReader),
         features, new RetrieveGherkinMappingsHandler(mappings), new PreparedWorkflowContracts(orderApi::contract),
         new FlatWorkflowDocuments(), new RetrieveTeamLinksHandler(links),
         new ListObservedExchangesHandler(traffic, traffic, traffic),
         new RetrieveDisabledAlgorithmsHandler(new InMemoryTeamFolder()));
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final PreviewScenarioWorkflowsHandler preview = new PreviewScenarioWorkflowsHandler(compose, checks,
         new ProposeContractLinksHandler(sources));
   private final DownloadScenarioWorkflowHandler download = new DownloadScenarioWorkflowHandler(compose, checks);
   private final DownloadContractLinksHandler contractDownload = new DownloadContractLinksHandler(preview);

   private ScenarioWorkflowsPreview previewed;
   private ScenarioWorkflowFile downloaded;
   private ContractLinksFile downloadedContract;
   private RuntimeException refusal;

   public ScenarioWorkflowsSteps() {
      contractReader.prepare(CONTRACT_FILE, ContractMother.restContract(ORDER_API.displayName(),
            List.of(new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"))));
   }

   @Given("le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations, ses exemples nommés et ses links :")
   public void orderApi(DataTable operations) {
      operations.asMaps()
            .forEach(row -> orderApi.operation(row.get("opération"), row.get("operationId"),
                  Integer.parseInt(row.get("succès")),
                  Arrays.stream(row.get("exemples").split(",")).map(String::strip).toList(),
                  row.get("links") == null ? "" : row.get("links")));
   }

   @Given("^la création « ([^»]+) » renvoie l'id ([^ ]+) au statut ([^ ]+)$")
   public void creation(String example, String id, String status) {
      orderApi.body("createOrder", example, "/id", id);
      orderApi.body("createOrder", example, "/status", status);
   }

   @Given("^le paiement « ([^»]+) » paie la commande ([^ ]+) et renvoie l'id ([^ ]+)$")
   public void payment(String example, String order, String id) {
      orderApi.parameter("payOrder", example, "orderId", order);
      orderApi.body("payOrder", example, "/id", id);
   }

   @Given("^la relecture « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+), « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+), « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+)$")
   public void readings(String first, String firstId, String firstStatus, String second, String secondId,
         String secondStatus, String third, String thirdId, String thirdStatus) {
      reading(first, firstId, firstStatus);
      reading(second, secondId, secondStatus);
      reading(third, thirdId, thirdStatus);
   }

   @Given("^la relecture « ([^»]+) » relit ([^ ]+)$")
   public void paymentReading(String example, String id) {
      orderApi.parameter("getPayment", example, "paymentId", id);
      orderApi.body("getPayment", example, "/id", id);
   }

   @Given("^le statut d'une commande relue est l'un de (.+)$")
   public void statuses(String values) {
      orderApi.enumerate("getOrder", "status", Arrays.stream(values.split(",")).map(String::strip).toList());
   }

   @Given("^\\.foundry/mappings\\.yaml de l'équipe de Claire relie les motifs de pas :$")
   public void patterns(DataTable patterns) {
      patterns.asMaps().forEach(row -> mappings.pattern(row.get("motif"), row.get("opération")));
   }

   @Given("^le fichier « ([^»]+) » avec le scénario « ([^»]+) » et ses pas :$")
   public void scenario(String path, String name, List<String> steps) {
      features.scenario(path, name, steps);
   }

   @Given("^le fichier « ([^»]+) » dont le contexte \\(Background\\) a les pas :$")
   public void background(String path, List<String> steps) {
      features.background(path, steps);
   }

   @Given("^le fichier « ([^»]+) » avec le scénario « ([^»]+) » dont le pas fait (\\d+) caractères$")
   public void longStep(String path, String name, int length) {
      String start = "Claire crée une commande ";
      features.scenario(path, name, List.of(start + "x".repeat(length - start.length())));
   }

   @Given("^\\.foundry\\/mappings\\.yaml ajoute un motif de (\\d+) paramètres$")
   public void patternWithParameters(int count) {
      mappings.pattern(IntStream.range(0, count).mapToObj(index -> "{p" + index + "}").collect(Collectors.joining(" ")),
            "POST /orders");
   }

   @Given("Order API 1.3 importée dans Microcks depuis le dépôt de l'équipe des commandes")
   public void orderApiOfTheOrdersTeam() {
      sources.importApi(ORDER_API, CONTRACT_FILE, CONTRACT.content(),
            new ContractOutline(ORDER_API, new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of())))));
      sources.importFrom(ORDER_API, new RepositoryName(Forge.GITHUB, "orders/order-api"));
      sources.bind(ORDERS_TEAM, new RepositoryScope(Forge.GITHUB, "orders/*"));
   }

   @When("Claire construit les workflows")
   @When("Claire prévisualise les workflows")
   public void build() {
      refusal = null;
      try {
         previewed = preview.handle(new PreviewScenarioWorkflows(PAYMENTS_TEAM, CONTRACT, features.documents()));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @When("^Claire télécharge le workflow de « ([^»]+) » sans l'avoir prévisualisé$")
   public void downloadUnpreviewed(String name) {
      fetch(composedId(name), () -> "0".repeat(64));
   }

   @When("^Claire télécharge le workflow de « ([^»]+) » qu'elle a prévisualisé$")
   public void downloadPreviewed(String name) {
      fetch(workflow(name).workflowId(), () -> delivery(name).digest());
   }

   @When("^Claire télécharge le workflow « ([^»]+) » qu'elle a prévisualisé$")
   public void downloadPreviewedById(String workflowId) {
      fetch(workflowId, () -> previewed.deliveries().stream()
            .filter(delivery -> delivery.workflowId().equals(workflowId)).findFirst().orElseThrow().digest());
   }

   @Then("^un document Arazzo 1\\.1 de (\\d+) étapes est proposé pour « ([^»]+) », dans le fichier « ([^»]+) »$")
   public void proposed(int steps, String name, String file) {
      ScenarioWorkflowView workflow = workflow(name);
      assertTrue(workflow.built(), workflow.toString());
      assertEquals(file, workflow.file());
      assertTrue(workflow.document().startsWith("arazzo: 1.1.0\n"), workflow.document());
      assertEquals(steps, lines(workflow, " > stepId: ").size(), workflow.document());
      assertEquals(steps, workflow.steps().size());
   }

   @Then("sa structure est validée par Foundry")
   public void structureValidated() {
      WorkflowDeliveryView delivery = delivery("Payer une commande");
      assertTrue(delivery.checks().deliverable(), delivery.toString());
      assertEquals(List.of("passed"), delivery.checks().checks().stream()
            .filter(check -> check.check().equals(ARAZZO_CHECK)).map(CheckVerdict::outcome).toList());
   }

   @Then("^les étapes de « ([^»]+) » sont :$")
   public void steps(String name, DataTable expected) {
      assertEquals(
            expected.asMaps().stream().map(row -> List.of(row.get("étape"), row.get("opération"), row.get("exemple")))
                  .toList(),
            workflow(name).steps().stream().map(step -> List.of(step.stepId(), step.operation(), step.example()))
                  .toList());
   }

   @Then("chaque étape du document référence son opération et son exemple")
   public void documentReferences() {
      ScenarioWorkflowView workflow = workflow("Payer une commande");
      assertEquals(workflow.steps().stream().map(this::identifier).toList(), lines(workflow, " > operationId: "));
      assertEquals(workflow.steps().stream().map(WorkflowStepView::example).toList(),
            lines(workflow, " > x-foundry-example: "));
   }

   @Then("^l'étape « ([^»]+) » produit « ([^»]+) » depuis « ([^»]+) »$")
   public void produces(String stepId, String output, String expression) {
      assertEquals(List.of(new StepOutputView(output, expression, "contract")), step(stepId).outputs());
   }

   @Then("^l'étape « ([^»]+) » consomme « ([^»]+) » produit par « ([^»]+) »$")
   public void consumes(String stepId, String parameter, String producer) {
      assertEquals(List.of(new StepInputView(parameter, "path", producer, parameter, "contract")),
            step(stepId).inputs());
      assertTrue(workflow("Payer une commande").document()
            .contains("value: $steps." + producer + ".outputs." + parameter + "\n"));
   }

   @Then("^l'exemple de « ([^»]+) » relit l'id ([^ ]+) que l'exemple de « ([^»]+) » a créé$")
   public void coherentExample(String reader, String id, String creator) {
      Map<String, String> readings = Map.of("commande-en-attente", "ORD-104233", "autre-commande", "ORD-999999",
            "commande-payee", "ORD-104233");
      assertEquals("commande-creee", step(creator).example());
      assertEquals(id, readings.get(step(reader).example()));
   }

   @Then("^le critère de succès de « ([^»]+) » est « ([^»]+) »$")
   public void criterion(String stepId, String criterion) {
      assertEquals(List.of("$statusCode == 200", criterion), step(stepId).criteria());
   }

   @Then("^aucun workflow n'est proposé pour « ([^»]+) »$")
   public void notProposed(String name) {
      ScenarioWorkflowView workflow = workflow(name);
      assertFalse(workflow.built(), workflow.toString());
      assertEquals("", workflow.document());
      assertEquals("", workflow.file());
      assertTrue(
            previewed.deliveries().stream().noneMatch(delivery -> delivery.workflowId().equals(workflow.workflowId())));
   }

   @Then("^l'étape « ([^»]+) » est signalée « ([^»]+) » pour « ([^»]+) »$")
   public void flagged(String text, String flag, String detail) {
      WorkflowStepView step = stepWithText(text);
      assertEquals(List.of(flag, detail), List.of(step.flag(), step.detail()));
   }

   @Then("^les étapes « ([^»]+) » et « ([^»]+) » ne sont pas signalées$")
   public void notFlagged(String first, String second) {
      assertEquals(List.of("", ""), List.of(stepWithText(first).flag(), stepWithText(second).flag()));
   }

   @Then("^son pas est signalé « ([^»]+) »$")
   public void longStepFlagged(String flag) {
      assertEquals(List.of(flag), workflow("Un pas trop long").steps().stream().map(WorkflowStepView::flag).toList());
   }

   @Then("^(\\d+) motif est compté non lu$")
   public void unreadPatterns(int count) {
      assertTrue(previewed.workflows().unread().contains(new UnreadView("pattern", count)),
            previewed.workflows().unread().toString());
   }

   @Then("^le téléchargement est refusé : le workflow de « ([^»]+) » n'est plus celui prévisualisé$")
   public void outdated(String name) {
      ScenarioWorkflowOutdated outdated = assertInstanceOf(ScenarioWorkflowOutdated.class, refusal);
      assertEquals(composedId(name), outdated.workflowId());
   }

   @Then("^le fichier Arazzo téléchargé est « ([^»]+) » et son contenu est le document prévisualisé$")
   public void downloadedAsPreviewed(String name) {
      assertEquals(name, downloaded.name());
      assertEquals(workflow("Payer une commande").document(), downloaded.content());
   }

   @Then("^le fichier Arazzo téléchargé est « ([^»]+) » et son contenu est le document prévisualisé du workflow « ([^»]+) », de (\\d+) étapes$")
   public void downloadedAsPreviewedById(String name, String workflowId, int steps) {
      ScenarioWorkflowView workflow = workflows().workflows().stream()
            .filter(view -> view.workflowId().equals(workflowId)).findFirst().orElseThrow();
      assertEquals(name, downloaded.name());
      assertEquals(workflow.document(), downloaded.content());
      assertEquals(steps, workflow.steps().size());
   }

   @Then("^(\\d+) workflows sont proposés pour le scénario « ([^»]+) » : « ([^»]+) » et « ([^»]+) »$")
   public void sameReference(int count, String name, String first, String second) {
      assertEquals(List.of(first, second), workflows().workflows().stream()
            .filter(workflow -> workflow.name().equals(name)).map(ScenarioWorkflowView::workflowId).toList());
      assertEquals(List.of(first, second),
            previewed.deliveries().stream().map(WorkflowDeliveryView::workflowId).toList());
      assertEquals(count, previewed.deliveries().stream().map(WorkflowDeliveryView::scenario)
            .filter(reference(name)::equals).count());
   }

   @Then("la construction est refusée : Order API 1.3 appartient à l'équipe des commandes")
   public void ownedByAnotherTeam() {
      ApiOwnedByAnotherTeam refused = assertInstanceOf(ApiOwnedByAnotherTeam.class, refusal);
      assertEquals(ORDER_API, refused.api());
      assertEquals(List.of(ORDERS_TEAM), refused.owner().teams());
   }

   @Given("^le paiement « ([^»]+) » paie la commande ([^ ]+) et renvoie le paymentId ([^ ]+)$")
   public void paymentWithItsPaymentId(String example, String order, String paymentId) {
      orderApi.parameter("payOrder", example, "orderId", order);
      orderApi.body("payOrder", example, "/paymentId", paymentId);
   }

   @Given("^la relecture « ([^»]+) » relit la commande ([^ ]+) au statut ([^ ]+)$")
   public void orderReading(String example, String id, String status) {
      reading(example, id, status);
   }

   @Given("^l'en-tête « Location: ([^»]+) » observé sur (\\d+) créations « ([^»]+) » qui renvoient l'id ([^ ]+)$")
   public void observedLocations(String location, int creations, String operation, String id) {
      traffic.creations(PAYMENTS_TEAM, operation, creations, location,
            "{\"id\":\"" + id + "\",\"status\":\"CREATED\"}");
   }

   @Given("^\\.foundry/dictionaries/links\\.yaml de l'équipe de Claire déclare les liens :$")
   public void declaredLinks(DataTable declared) {
      declared.asMaps().forEach(
            row -> links.link(row.get("opération"), row.get("cible"), row.get("paramètre"), row.get("expression")));
   }

   @Given("^le contrat Order API 1\\.3 reçoit l'entrée links en (\\d+) lignes$")
   public void patchedContract(int lines) {
      sources.revise(CONTRACT.content(), CONTRACT.content() + "\n" + IntStream.range(0, lines)
            .mapToObj(line -> "# links entry, line " + (line + 1)).collect(Collectors.joining("\n")));
   }

   @When("^Claire valide le workflow de « ([^»]+) »$")
   public void validate(String name) {
      build();
      assertTrue(workflow(name).built(), workflow(name).toString());
   }

   @When("Claire télécharge le contrat avec ses links sans l'avoir prévisualisé")
   public void downloadContractUnpreviewed() {
      fetchContract("0".repeat(64));
   }

   @When("Claire télécharge le contrat avec ses links qu'elle a prévisualisé")
   public void downloadContractPreviewed() {
      fetchContract(previewed.links().digest());
   }

   @Then("^le lien de « ([^»]+) » vers la relecture « ([^»]+) » est déduit de l'en-tête Location observé sur (\\d+) créations$")
   public void deduced(String operation, String target, int calls) {
      assertEquals(List.of(List.of(operation, target, String.valueOf(calls))), workflows().deducedLinks().stream()
            .map(link -> List.of(link.operation(), link.target(), String.valueOf(link.calls()))).toList());
   }

   @Then("^dans « ([^»]+) », l'étape « ([^»]+) » consomme « ([^»]+) » que « ([^»]+) » produit depuis « ([^»]+) », par le lien « ([^»]+) »$")
   public void chainedBy(String name, String consumer, String parameter, String producer, String expression,
         String origin) {
      ScenarioWorkflowView workflow = workflow(name);
      assertEquals(List.of(new StepInputView(parameter, "path", producer, parameter, origin)),
            step(workflow, consumer).inputs());
      assertEquals(List.of(new StepOutputView(parameter, expression, origin)), step(workflow, producer).outputs());
      assertTrue(workflow.document().contains("value: $steps." + producer + ".outputs." + parameter + "\n"),
            workflow.document());
   }

   @Then("^l'ajout de (\\d+) entrée links au contrat Order API 1\\.3 est proposé : sous la réponse (\\d+) de « ([^»]+) », le lien « ([^»]+) » donne à « ([^»]+) » la valeur « ([^»]+) », déduit de (\\d+) en-têtes Location$")
   public void linksProposed(int entries, String status, String operation, String name, String parameter,
         String expression, int calls) {
      ContractLinksPreview proposed = previewed.links();
      assertEquals(CONTRACT_FILE, proposed.file());
      assertEquals(entries, proposed.links().size(), proposed.toString());
      DeducedLinkView link = proposed.links().getFirst();
      assertEquals(List.of(operation, status, name, String.valueOf(calls)),
            List.of(link.operation(), link.status(), link.targetId(), String.valueOf(link.calls())));
      assertEquals(List.of(new LinkParameterView(parameter, expression)), link.parameters());
      List<ContractEdit> asked = sources.edits().getLast();
      assertEquals(entries, asked.size());
      LinkAddition addition = assertInstanceOf(LinkAddition.class, asked.getFirst());
      assertEquals(List.of(operation, status, name, name), List.of(addition.site().operation().value(),
            addition.site().status(), addition.link().heading().name(), addition.link().call().operation()));
      assertEquals(Map.of(parameter, expression), addition.link().call().parameters());
      assertTrue(addition.link().heading().description().contains(String.valueOf(calls)));
   }

   @Then("^le patch proposé est minimal : (\\d+) lignes ajoutées, aucune retirée$")
   public void minimalPatch(int added) {
      assertEquals(List.of(added, 0), List.of(previewed.links().addedLines(), previewed.links().removedLines()));
   }

   @Then("le téléchargement du contrat est refusé : ce n'est plus le patch prévisualisé")
   public void contractOutdated() {
      ContractLinksOutdated outdated = assertInstanceOf(ContractLinksOutdated.class, refusal);
      assertEquals(CONTRACT_FILE, outdated.contract());
   }

   @Then("^le contrat téléchargé est « ([^»]+) », le patch prévisualisé$")
   public void contractDownloaded(String name) {
      assertEquals(null, refusal);
      assertEquals(name, downloadedContract.name());
      assertEquals(previewed.links().digest(), ContractCorrections.digest(downloadedContract.content()));
      assertTrue(downloadedContract.content().startsWith(CONTRACT.content() + "\n"), downloadedContract.content());
   }

   private void fetchContract(String digest) {
      refusal = null;
      try {
         downloadedContract = contractDownload
               .handle(new DownloadContractLinks(PAYMENTS_TEAM, CONTRACT, features.documents(), digest));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   private static WorkflowStepView step(ScenarioWorkflowView workflow, String stepId) {
      return workflow.steps().stream().filter(step -> step.stepId().equals(stepId)).findFirst()
            .orElseThrow(() -> new AssertionError("no step " + stepId + " in " + workflow));
   }

   private void reading(String example, String id, String status) {
      orderApi.parameter("getOrder", example, "orderId", id);
      orderApi.body("getOrder", example, "/id", id);
      orderApi.body("getOrder", example, "/status", status);
   }

   private void fetch(String workflowId, Supplier<String> digest) {
      refusal = null;
      try {
         downloaded = download.handle(
               new DownloadScenarioWorkflow(PAYMENTS_TEAM, CONTRACT, features.documents(), workflowId, digest.get()));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   /** The id of the workflow of that scenario, composed without a preview. */
   private String composedId(String name) {
      return compose.handle(new ComposeScenarioWorkflows(PAYMENTS_TEAM, CONTRACT, features.documents())).workflows()
            .stream().filter(workflow -> workflow.name().equals(name)).findFirst().orElseThrow().workflowId();
   }

   private static String reference(String name) {
      return ScenarioReference.of("features/order-flow.feature", name).text();
   }

   private ScenarioWorkflows workflows() {
      assertEquals(null, refusal);
      return previewed.workflows();
   }

   private ScenarioWorkflowView workflow(String name) {
      return workflows().workflows().stream().filter(workflow -> workflow.name().equals(name)).findFirst()
            .orElseThrow(() -> new AssertionError("no workflow for " + name + " in " + workflows()));
   }

   private WorkflowDeliveryView delivery(String name) {
      String workflowId = workflow(name).workflowId();
      return previewed.deliveries().stream().filter(delivery -> delivery.workflowId().equals(workflowId)).findFirst()
            .orElseThrow(() -> new AssertionError("no delivery for " + name + " in " + previewed.deliveries()));
   }

   private WorkflowStepView step(String stepId) {
      return workflow("Payer une commande").steps().stream().filter(step -> step.stepId().equals(stepId)).findFirst()
            .orElseThrow(() -> new AssertionError("no step " + stepId));
   }

   private WorkflowStepView stepWithText(String text) {
      return workflows().workflows().stream().flatMap(workflow -> workflow.steps().stream())
            .filter(step -> step.text().equals(text)).findFirst()
            .orElseThrow(() -> new AssertionError("no step « " + text + " » in " + workflows()));
   }

   private String identifier(WorkflowStepView step) {
      return Map.of("POST /orders", "createOrder", "POST /orders/{orderId}/payments", "payOrder",
            "GET /orders/{orderId}", "getOrder", "GET /payments/{paymentId}", "getPayment").get(step.operation());
   }

   private static List<String> lines(ScenarioWorkflowView workflow, String key) {
      Pattern line = Pattern.compile("^workflows\\[0] > steps\\[\\d+]" + Pattern.quote(key) + "(.*)$");
      return workflow.document().lines().map(line::matcher).filter(Matcher::matches).map(found -> found.group(1))
            .toList();
   }
}
