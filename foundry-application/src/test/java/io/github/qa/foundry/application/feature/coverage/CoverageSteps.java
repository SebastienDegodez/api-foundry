package io.github.qa.foundry.application.feature.coverage;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.ProposalNoteDraft;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.ScenarioDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.command.RejectItem;
import io.github.qa.foundry.application.proposal.command.RejectItemHandler;
import io.github.qa.foundry.application.proposal.query.OperationCoverage;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTraces;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTracesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContract;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContractHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioTraceReport;
import io.github.qa.foundry.application.proposal.query.TechniqueCode;
import io.github.qa.foundry.domain.proposal.DecisionReason;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * Bindings of coverage.feature: the producer's submission is the given (the
 * published records of {@code SubmitProposal}), then the queries the entry
 * point chains when Claire opens the coverage, as the CLI does:
 * {@code RetrieveSourceContract}, the contract's operations,
 * {@code ReportOperationCoverage}, {@code ReportScenarioTraces}. The contract
 * is read by Test design's {@code InspectContract} at the entry point, proven
 * by the foundry-app journey; here the steps give its operations. Scenario
 * names start with their number (S1_…S4_).
 */
public class CoverageSteps {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final ProposalId PROPOSAL = new ProposalId("coverage-1");
   private static final String NOMINAL = "nominal";
   private static final SubmittedFile CONTRACT = new SubmittedFile("payments.yaml", "openapi: 3.0.3");

   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final List<OperationKey> operations = new ArrayList<>();
   private final List<ReviewItemDraft> items = new ArrayList<>();
   private final List<ProposalNoteDraft> notes = new ArrayList<>();
   private boolean submitted;
   private Optional<SourceContract> contract = Optional.empty();
   private OperationCoverageReport coverage;
   private ScenarioTraceReport scenarios;

   // S1_Chaque technique affiche les opérations couvertes sur le total
   @Given("^une proposition sur un contrat de (\\d+) opérations, avec son contrat$")
   public void aProposalOnAContractOf(int count) {
      IntStream.rangeClosed(1, count).mapToObj(index -> new OperationKey("GET /resources/" + index))
            .forEach(operations::add);
      operations.forEach(operation -> items.add(new ReviewItemDraft(operation, NOMINAL, NOMINAL)));
   }

   @Given("^des exemples « ([^»]+) » pour (\\d+) opérations et « ([^»]+) » pour (\\d+) opérations$")
   public void examplesForOperations(String first, int firstCount, String second, int secondCount) {
      examplesOf(first, firstCount);
      examplesOf(second, secondCount);
   }

   // S2_Un exemple rejeté ne couvre plus son opération
   @Given("^Claire rejette l'exemple « ([^»]+) » de l'opération (\\d+)$")
   public void claireRejectsTheExampleOf(String technique, int rank) {
      submit();
      new RejectItemHandler(proposals, proposals::save, new InMemoryDecisionJournal(), new FixedDecisionClock()).handle(
            new RejectItem(PROPOSAL, PAYMENTS, new ReviewItemKey(operations.get(rank - 1), new ItemName(technique)),
                  new Reviewer("Claire"), new DecisionReason("doublon")));
   }

   // S3_Une opération sans exemple d'erreur est signalée sans cas d'erreur
   @Given("^une proposition sur « ([^»]+) » dont « ([^»]+) » n'a qu'un exemple nominal$")
   public void aProposalWhoseOperationHasOnlyANominal(String api, String operation) {
      OperationKey key = new OperationKey(operation);
      operations.add(key);
      items.add(new ReviewItemDraft(key, NOMINAL, NOMINAL));
   }

   @Given("^« ([^»]+) » a un exemple nominal et un exemple « ([^»]+) »$")
   public void anOperationWithANominalAndAnError(String operation, String technique) {
      OperationKey key = new OperationKey(operation);
      operations.add(key);
      items.add(new ReviewItemDraft(key, NOMINAL, NOMINAL));
      items.add(new ReviewItemDraft(key, technique, technique));
   }

   // S4_La couverture Gherkin affiche les scénarios reliés sur le total
   @Given("^une proposition issue de (\\d+) scénarios dont (\\d+) reliés à une opération du contrat$")
   public void aProposalFromScenarios(int count, int linked) {
      OperationKey order = new OperationKey("POST /orders");
      operations.add(order);
      IntStream.rangeClosed(1, linked)
            .forEach(rank -> items.add(new ReviewItemDraft(order, "scenario-" + rank, "gherkin", Optional.empty(),
                  List.of(), List.of(), Optional.of(new ScenarioDraft(reference(rank), "tag")))));
      IntStream.rangeClosed(linked + 1, count)
            .forEach(rank -> notes.add(new ProposalNoteDraft("UncoveredScenario", List.of(reference(rank)))));
   }

   @When("Claire ouvre la couverture")
   public void claireOpensTheCoverage() {
      submit();
      contract = new RetrieveSourceContractHandler(proposals).handle(new RetrieveSourceContract(PROPOSAL, PAYMENTS));
      coverage = new ReportOperationCoverageHandler(proposals)
            .handle(new ReportOperationCoverage(PROPOSAL, PAYMENTS, operations));
      scenarios = new ReportScenarioTracesHandler(proposals).handle(new ReportScenarioTraces(PROPOSAL, PAYMENTS));
   }

   @Then("^la couverture de « ([^»]+) » affiche (\\d+) opérations sur (\\d+)$")
   public void theCoverageOfTheTechniqueReads(String technique, int covered, int total) {
      assertNotNull(coverage, "la couverture est publiée");
      assertEquals(CONTRACT.content(), contract.orElseThrow().content().value(), "le contrat de la proposition");
      assertEquals(covered, coverage.coveredBy(new TechniqueCode(technique)), "opérations couvertes");
      assertEquals(total, coverage.operationCount(), "opérations du contrat");
   }

   @Then("^l'opération « ([^»]+) » est signalée sans cas d'erreur$")
   public void theOperationIsFlaggedWithoutErrorCase(String operation) {
      assertFalse(coverageOf(operation).hasError(), operation + " sans cas d'erreur");
   }

   @Then("^l'opération « ([^»]+) » n'est pas signalée$")
   public void theOperationIsNotFlagged(String operation) {
      assertTrue(coverageOf(operation).hasError(), operation + " a un cas d'erreur");
   }

   @Then("^la couverture Gherkin affiche (\\d+) sur (\\d+)$")
   public void theGherkinCoverageReads(int traced, int total) {
      assertNotNull(scenarios, "la couverture Gherkin est publiée");
      assertEquals(traced, scenarios.traced(), "scénarios reliés");
      assertEquals(total, scenarios.scenarios(), "scénarios lus");
   }

   private void examplesOf(String technique, int count) {
      operations.stream().limit(count)
            .forEach(operation -> items.add(new ReviewItemDraft(operation, technique, technique)));
   }

   private void submit() {
      if (submitted) {
         return;
      }
      submitted = true;
      new SubmitProposalHandler(proposals::save).handle(new SubmitProposal(PROPOSAL.value(), PAYMENTS, "Payment API",
            "2.1", "payment-api-2.1", List.of(), items, List.of(), List.of(), notes, Optional.of(CONTRACT)));
   }

   private OperationCoverage coverageOf(String operation) {
      assertNotNull(coverage, "la couverture est publiée");
      return coverage.operations().stream().filter(line -> line.operation().value().equals(operation)).findFirst()
            .orElseThrow();
   }

   private static String reference(int rank) {
      return "features/payments.feature#scenario-" + rank;
   }
}
