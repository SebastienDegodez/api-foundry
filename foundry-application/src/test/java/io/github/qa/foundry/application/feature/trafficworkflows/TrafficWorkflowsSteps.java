package io.github.qa.foundry.application.feature.trafficworkflows;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.api.CorrelationView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.WorkflowStepView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.JourneyView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.TrafficWorkflowView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.VariantView;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.scenarioworkflows.ClaireLinks;
import io.github.qa.foundry.application.feature.scenarioworkflows.FlatWorkflowDocuments;
import io.github.qa.foundry.application.feature.scenarioworkflows.OrderApiWorkflowContract;
import io.github.qa.foundry.application.feature.scenarioworkflows.PreparedWorkflowContracts;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.query.ContractCorrections;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflow;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficWorkflows;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficWorkflowsHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowFile;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.application.proposal.query.TrafficWorkflowsPreview;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Bindings of traffic-workflows.feature: the scenarios enter through Test
 * design's {@code ComposeTrafficWorkflows} and Proposal and decision's
 * {@code PreviewTrafficWorkflows} and {@code DownloadTrafficWorkflow}, wired as
 * the composition root wires them. The traffic is the in-memory exchange log
 * {@link CorrelatedTraffic}, read through Traffic observation's
 * {@code ListObservedExchanges}; Order API 1.3 is the in-memory
 * {@link OrderApiWorkflowContract}; Microcks, for the API ownership rule, is
 * the in-memory {@link CorrectionSources}; the document is written by
 * {@link FlatWorkflowDocuments}, one line per scalar; the format checks pass
 * ({@link ScriptedDeliveryChecks}). Scenario names start with their number
 * (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class TrafficWorkflowsSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final String CONTRACT_FILE = "order-api-1.3.yaml";
   private static final ContractDocument CONTRACT = new ContractDocument(CONTRACT_FILE, "openapi: 3.0.3");
   private static final String ARAZZO_CHECK = "arazzo-1.1";
   private static final Pattern EXAMPLE = Pattern
         .compile("« ([^»]+) » (?:crée|paie|relit) ([^ ,]+)(?: et crée ([^ ,]+))?");

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final CorrelatedTraffic traffic = new CorrelatedTraffic();
   private final ComposeTrafficWorkflowsHandler compose = new ComposeTrafficWorkflowsHandler(
         new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), contractReader),
         new PreparedWorkflowContracts(orderApi::contract), new FlatWorkflowDocuments(),
         new RetrieveTeamLinksHandler(new ClaireLinks(PAYMENTS_TEAM)),
         new ListObservedExchangesHandler(traffic, traffic, traffic));
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final PreviewTrafficWorkflowsHandler preview = new PreviewTrafficWorkflowsHandler(compose, checks);
   private final DownloadTrafficWorkflowHandler download = new DownloadTrafficWorkflowHandler(compose, checks);

   private CorrelationView correlation;
   private TrafficWorkflowsPreview previewed;
   private ScenarioWorkflowFile downloaded;

   public TrafficWorkflowsSteps() {
      contractReader.prepare(CONTRACT_FILE, ContractMother.restContract("Order API",
            List.of(new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"))));
   }

   @Given("le contrat Order API 1.3 des parcours de Claire, avec ses opérations, ses exemples nommés et ses links :")
   public void orderApi(DataTable operations) {
      operations.asMaps()
            .forEach(row -> orderApi.operation(row.get("opération"), row.get("operationId"),
                  Integer.parseInt(row.get("succès")),
                  Arrays.stream(row.get("exemples").split(",")).map(String::strip).toList(),
                  row.get("links") == null ? "" : row.get("links")));
   }

   @Given("^dans ce contrat, (.+)$")
   public void examples(String written) {
      Matcher example = EXAMPLE.matcher(written);
      example.find();
      orderApi.body("createOrder", example.group(1), "/id", example.group(2));
      example.find();
      orderApi.parameter("payOrder", example.group(1), "orderId", example.group(2));
      orderApi.body("payOrder", example.group(1), "/id", example.group(3));
      example.find();
      orderApi.parameter("getOrder", example.group(1), "orderId", example.group(2));
      orderApi.body("getOrder", example.group(1), "/id", example.group(2));
      example.find();
      orderApi.parameter("getPayment", example.group(1), "paymentId", example.group(2));
      orderApi.body("getPayment", example.group(1), "/id", example.group(2));
   }

   @Given("^(\\d+) sessions observées, chacune corrélée par son en-tête « ([^»]+) », qui appellent dans l'ordre :$")
   public void headerSessions(int count, String header, List<String> operations) {
      traffic.sessions(PAYMENTS_TEAM, count, header, operations);
   }

   @Given("^(\\d+) sessions observées, chacune corrélée seulement par son trace_id, qui appellent dans l'ordre :$")
   public void traceSessions(int count, List<String> operations) {
      traffic.sessions(PAYMENTS_TEAM, count, "", operations);
   }

   @When("^Claire construit les workflows depuis le trafic corrélé par « ([^»]+) », trace_id en secours$")
   public void build(String header) {
      correlation = new CorrelationView(header, true);
      previewed = preview.handle(new PreviewTrafficWorkflows(PAYMENTS_TEAM, CONTRACT, correlation));
   }

   @When("^Claire télécharge le workflow « ([^»]+) » qu'elle a prévisualisé depuis le trafic$")
   public void downloadPreviewed(String workflowId) {
      downloaded = download
            .handle(new DownloadTrafficWorkflow(PAYMENTS_TEAM, CONTRACT, correlation, workflowId, delivery().digest()));
   }

   @Then("^un workflow de (\\d+) étapes est proposé depuis le trafic, dans le fichier « ([^»]+) »$")
   public void proposed(int steps, String file) {
      ScenarioWorkflowView workflow = only().workflow();
      assertTrue(workflow.built(), () -> "not built: " + workflow);
      assertEquals(steps, workflow.steps().size());
      assertEquals(file, workflow.file());
   }

   @Then("^ses étapes appellent dans l'ordre (.+)$")
   public void operations(String written) {
      List<String> expected = Pattern.compile("« ([^»]+) »").matcher(written).results().map(found -> found.group(1))
            .toList();
      assertEquals(expected, only().workflow().steps().stream().map(WorkflowStepView::operation).toList());
   }

   @Then("^il est corrélé par « ([^»]+) » sur (\\d+) sessions, sans être marqué à revoir$")
   public void correlated(String correlation, int sessions) {
      JourneyView journey = only().journey();
      assertEquals(List.of(correlation, sessions, false),
            List.of(journey.correlation(), journey.sessions(), journey.review()));
   }

   @Then("^il est corrélé par « ([^»]+) » sur (\\d+) sessions, marqué à revoir$")
   public void toReview(String correlation, int sessions) {
      JourneyView journey = only().journey();
      assertEquals(List.of(correlation, sessions, true),
            List.of(journey.correlation(), journey.sessions(), journey.review()));
   }

   @Then("la structure du workflow est validée par Foundry")
   public void structureValidated() {
      WorkflowDeliveryView delivery = delivery();
      assertTrue(delivery.checks().deliverable(), delivery.toString());
      assertEquals(List.of("passed"), delivery.checks().checks().stream()
            .filter(check -> check.check().equals(ARAZZO_CHECK)).map(CheckVerdict::outcome).toList());
   }

   @Then("^la variante « ([^»]+) » est listée sur (\\d+) sessions$")
   public void variant(String operations, int sessions) {
      assertEquals(List.of(new VariantView(List.of(operations.split(" → ")), sessions, 0)),
            only().journey().variants());
   }

   @Then("^le fichier téléchargé est « ([^»]+) », le document prévisualisé$")
   public void downloadedAsPreviewed(String name) {
      assertEquals(name, downloaded.name());
      assertEquals(only().workflow().document(), downloaded.content());
      assertEquals(delivery().digest(), ContractCorrections.digest(downloaded.content()));
   }

   @Then("aucun échange brut n'apparaît dans le document : ni identifiant de corrélation, ni trace_id, ni valeur de chemin, d'en-tête ou de corps observée")
   public void noRawExchange() {
      assertFalse(traffic.values().isEmpty());
      List<String> leaked = traffic.values().stream().filter(downloaded.content()::contains).toList();
      assertEquals(List.of(), leaked, downloaded.content());
   }

   private TrafficWorkflowView only() {
      List<TrafficWorkflowView> workflows = previewed.workflows().workflows();
      assertEquals(1, workflows.size(), () -> "one workflow expected: " + previewed.workflows());
      return workflows.get(0);
   }

   private WorkflowDeliveryView delivery() {
      String workflowId = only().workflow().workflowId();
      return previewed.deliveries().stream().filter(delivery -> delivery.workflowId().equals(workflowId)).findFirst()
            .orElseThrow(() -> new AssertionError("no delivery for " + workflowId + " in " + previewed.deliveries()));
   }
}
