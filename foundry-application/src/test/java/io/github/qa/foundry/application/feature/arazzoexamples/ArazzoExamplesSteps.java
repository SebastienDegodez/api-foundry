package io.github.qa.foundry.application.feature.arazzoexamples;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.command.ArazzoExamples;
import io.github.qa.foundry.application.design.command.ArazzoExamples.ArazzoStepView;
import io.github.qa.foundry.application.design.command.ArazzoExamples.PropagatedView;
import io.github.qa.foundry.application.design.command.GenerateArazzoExamples;
import io.github.qa.foundry.application.design.command.GenerateArazzoExamplesHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.scenarioworkflows.OrderApiWorkflowContract;
import io.github.qa.foundry.application.feature.scenarioworkflows.PreparedWorkflowContracts;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Bindings of arazzo-examples.feature: the generation enters through
 * {@code GenerateArazzoExamples}, wired as the composition root wires it, with
 * the team space's seed; Order API 1.3 is in-memory, in the shapes the
 * {@code WorkflowContracts} gateway ({@link OrderApiWorkflowContract}) and the
 * contract reader of a generation ({@link OrderApiRestContract}) answer; the
 * existing Arazzo is the table of the scenario ({@link PreparedArazzo}). The
 * Jackson reading of a real Arazzo document, the swagger-parser reading of the
 * contract and the APIExamples writer are proven by the foundry-infrastructure
 * and foundry-app tests. Scenario names start with their number (S1_, S2_) so
 * that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ArazzoExamplesSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-52");
   private static final String CONTRACT_FILE = "order-api-1.3.yaml";
   private static final ContractDocument CONTRACT = new ContractDocument(CONTRACT_FILE, "openapi: 3.0.3");
   private static final String ARAZZO = "arazzo";

   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final OrderApiRestContract restContract = new OrderApiRestContract();
   private final PreparedArazzo arazzo = new PreparedArazzo();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();

   private ExampleSet written = new ExampleSet(List.of());
   private ArazzoExamples completed;

   @Given("le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations :")
   public void orderApi(DataTable operations) {
      operations.asMaps().forEach(row -> {
         orderApi.operation(row.get("opération"), row.get("operationId"), Integer.parseInt(row.get("succès")),
               List.of(), "");
         restContract.operation(row.get("opération"), row.get("succès"));
      });
   }

   @Given("^le statut d'une commande d'Order API 1.3 est l'un de (.+)$")
   public void statuses(String values) {
      List<String> statuses = Arrays.stream(values.split(",")).map(String::strip).toList();
      List.of("createOrder", "getOrder").forEach(identifier -> orderApi.enumerate(identifier, "status", statuses));
      restContract.statuses(statuses);
   }

   @Given("^l'exemple accepté « ([^»]+) » de createOrder renvoie l'id ([^ ]+) au statut ([A-Z]+)$")
   public void acceptedCreation(String example, String order, String status) {
      orderApi.example("createOrder", example);
      orderApi.body("createOrder", example, "/id", order);
      orderApi.body("createOrder", example, "/status", status);
   }

   @Given("^l'exemple accepté « ([^»]+) » de getOrder relit ([^ ]+) au statut ([A-Z]+)$")
   public void acceptedRead(String example, String order, String status) {
      orderApi.example("getOrder", example);
      orderApi.parameter("getOrder", example, "orderId", order);
      orderApi.body("getOrder", example, "/id", order);
      orderApi.body("getOrder", example, "/status", status);
   }

   @Given("^l'Arazzo « ([^»]+) » décrit le workflow « ([^»]+) » :$")
   public void existingArazzo(String file, String workflowId, DataTable steps) {
      arazzo.describe(file, workflowId, steps.asMaps());
   }

   @When("Claire génère les exemples du workflow")
   public void claireGenerates() {
      contractReader.prepare(CONTRACT_FILE, restContract.contract());
      InMemoryTeamFolder folder = new InMemoryTeamFolder();
      folder.configure(PAYMENTS_TEAM, "4211");
      CorrectionSources sources = new CorrectionSources();
      completed = new GenerateArazzoExamplesHandler(
            new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), contractReader),
            new RetrieveGenerationSettingsHandler(folder), arazzo, new PreparedWorkflowContracts(orderApi::contract),
            contractReader, (api, examples) -> {
               written = examples;
               return "APIExamples of " + api.displayName();
            }, new SubmitProposalHandler(proposals::save), new SeededDrawSource()).handle(new GenerateArazzoExamples(
                  PROPOSAL.value(), PAYMENTS_TEAM, CONTRACT, new ArazzoDocument(arazzo.file(), "arazzo: 1.1.0")));
   }

   @Then("chaque étape reçoit un exemple :")
   public void eachStepReceivesAnExample(DataTable expected) {
      assertEquals(expected.asLists().subList(1, expected.asLists().size()), steps().stream()
            .map(step -> List.of(step.stepId(), step.operation(), step.example(), step.reuse())).toList());
   }

   @Then("^les étapes « ([^»]+) » et « ([^»]+) » prennent ([^ ]+) = ([^ ]+) de « ([^»]+) »$")
   public void theStepsTake(String first, String second, String parameter, String value, String expression) {
      List.of(first, second).forEach(stepId -> assertEquals(List.of(new PropagatedView(parameter, expression, value)),
            step(stepId).values(), stepId));
      List.of(first, second).forEach(stepId -> assertEquals(Optional.of(value),
            parameterOf(designed(stepId), parameter), "exemple proposé de " + stepId));
   }

   @Then("^l'étape « ([^»]+) » prend en ([^ ]+) l'id que renvoie l'exemple de « ([^»]+) »$")
   public void theStepTakesTheIdentifierOf(String stepId, String parameter, String producer) {
      Optional<String> answered = field(designed(producer), "id");
      assertTrue(answered.isPresent(), "l'exemple de " + producer + " renvoie un id");
      assertEquals(answered, parameterOf(designed(stepId), parameter));
      assertEquals(answered.get(), step(stepId).values().getFirst().value());
   }

   @Then("^l'exemple de « ([^»]+) » renvoie le statut ([A-Z]+)$")
   public void theExampleAnswersTheStatus(String stepId, String status) {
      assertEquals(Optional.of(status), field(designed(stepId), "status"));
   }

   @Then("^(\\d+) exemples nouveaux sont proposés en revue, technique « ([^»]+) »$")
   public void newExamplesProposed(int count, String technique) {
      assertTrue(completed.submitted(), "une proposition est soumise");
      ProposalReview review = new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(PROPOSAL, PAYMENTS_TEAM));
      assertEquals(count, review.items().size(), review.items().toString());
      review.items().forEach(item -> assertEquals(technique, item.technique(), item.key().toString()));
      assertEquals(count, written.stream().toList().size());
   }

   @Then("^l'étape « ([^»]+) » est signalée ([A-Za-z]+), sur « ([^»]+) »$")
   public void theStepIsFlagged(String stepId, String flag, String detail) {
      assertEquals(List.of(flag, detail), List.of(step(stepId).flag(), step(stepId).detail()));
      assertEquals("", step(stepId).example());
   }

   @Then("^l'étape « ([^»]+) » reçoit tout de même un exemple qui relit ([^ ]+)$")
   public void theStepStillReceivesAnExample(String stepId, String order) {
      assertEquals("", step(stepId).flag());
      assertEquals(Optional.of(order), parameterOf(designed(stepId), "orderId"));
   }

   @Then("^l'étape « ([^»]+) » reçoit l'exemple « ([^»]+) », ([a-z]+)$")
   public void theStepReceivesTheExample(String stepId, String example, String reuse) {
      assertEquals(List.of(example, reuse), List.of(step(stepId).example(), step(stepId).reuse()));
   }

   @Then("^aucun exemple nouveau n'est proposé pour « ([^»]+) »$")
   public void noNewExampleFor(String operation) {
      assertEquals(List.of(), written.stream().filter(example -> example.operation().value().equals(operation))
            .map(Example::name).toList());
   }

   private List<ArazzoStepView> steps() {
      assertNotNull(completed, "les exemples sont générés");
      assertEquals(1, completed.workflows().size(), completed.toString());
      return completed.workflows().getFirst().steps();
   }

   private ArazzoStepView step(String stepId) {
      return steps().stream().filter(step -> step.stepId().equals(stepId)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune étape " + stepId + " dans " + completed));
   }

   private Example designed(String stepId) {
      String name = step(stepId).example();
      return written.stream().filter(example -> example.name().equals(name)).findFirst()
            .orElseThrow(() -> new AssertionError("aucun exemple proposé « " + name + " » pour " + stepId));
   }

   private static Optional<String> parameterOf(Example example, String name) {
      StringBuilder found = new StringBuilder();
      example.request().parameters().forEach((parameter, value) -> {
         if (parameter.equals(name)) {
            found.append(value.json().replace("\"", ""));
         }
      });
      return Optional.of(found.toString()).filter(text -> !text.isEmpty());
   }

   private static Optional<String> field(Example example, String name) {
      Matcher matcher = Pattern.compile("\"" + name + "\":\"([^\"]+)\"").matcher(
            example.response().payload().flatMap(payload -> payload.body()).map(ExampleValue::json).orElse(""));
      return matcher.find() ? Optional.of(matcher.group(1)) : Optional.empty();
   }
}
