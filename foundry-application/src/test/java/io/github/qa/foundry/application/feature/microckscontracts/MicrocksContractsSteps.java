package io.github.qa.foundry.application.feature.microckscontracts;

import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.OwnedApi;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.ListImportedApis;
import io.github.qa.foundry.application.design.query.ListImportedApisHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Bindings of microcks-contracts.feature: Microcks is an in-memory gateway
 * holding the APIs a scenario imported; the scenarios enter through the queries
 * of Test design ({@code ListImportedApis}, {@code RetrieveImportedContract},
 * {@code InspectContract}) and the {@code GenerateExamples} command. Scenario
 * names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class MicrocksContractsSteps {
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final List<OperationKey> ORDER_OPERATIONS = List.of(new OperationKey("POST /orders"),
         new OperationKey("GET /orders"), new OperationKey("GET /orders/{id}"), new OperationKey("PUT /orders/{id}"),
         new OperationKey("DELETE /orders/{id}"), new OperationKey("POST /orders/{id}/cancel"));
   private static final ContractDocument ORDER_CONTRACT_IN_MICROCKS = new ContractDocument("Order API-1.3.yaml",
         "contrat Order API 1.3 importé dans Microcks");
   private static final ContractDocument ORDER_CONTRACT_FILE = new ContractDocument("order-api-1.3.yaml",
         "contrat Order API 1.3 chargé depuis un fichier");
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final String PROPOSAL = "proposal-microcks";

   private final InMemoryMicrocks microcks = new InMemoryMicrocks();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final ListImportedApisHandler listImportedApis = new ListImportedApisHandler(
         new ApiOwnership(microcks, new IdentifyRepositoryOwnerHandler(RepositoryOwners::none)));
   private final RetrieveImportedContractHandler retrieveImportedContract = new RetrieveImportedContractHandler(
         microcks);
   private final InspectContractHandler inspectContract = new InspectContractHandler(contractReader);
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> api.displayName(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());

   private ContractOverview overview;
   private ContractDocument chosen;
   private RuntimeException listingRefusal;

   /**
    * Karim's team space has its seed, so that a generation can run; the seed
    * decides no outcome of these scenarios.
    */
   public MicrocksContractsSteps() {
      teamFolder.configure(PAYMENTS_TEAM, "4211");
   }

   // S1_Karim choisit Order API 1.3 importée dans Microcks et Foundry affiche ses
   // 6 opérations
   @Given("Order API 1.3 importée dans Microcks avec 6 opérations")
   public void orderApiImportedInMicrocks() {
      microcks.importApi(ORDER_API, ORDER_CONTRACT_IN_MICROCKS);
      contractReader.prepare(ORDER_CONTRACT_IN_MICROCKS.name(),
            ContractMother.restContract(ORDER_API.displayName(), ORDER_OPERATIONS));
   }

   @When("^Karim choisit « ([^»]+) » parmi les API de Microcks comme contrat d'entrée$")
   public void karimChoosesAnImportedApi(String api) {
      ApiIdentity listed = listImportedApis.handle(new ListImportedApis()).apis().stream().map(OwnedApi::api)
            .filter(candidate -> candidate.displayName().equals(api)).findFirst()
            .orElseThrow(() -> new AssertionError(api + " est proposée parmi les API de Microcks"));
      chosen = retrieveImportedContract.handle(new RetrieveImportedContract(listed));
      overview = inspectContract.handle(new InspectContract(chosen));
   }

   @Then("^Foundry affiche les (\\d+) opérations d'Order API 1.3$")
   public void foundryShowsTheOperations(int count) {
      assertNotNull(overview, "le contrat choisi est inspecté");
      assertEquals("Order API", overview.apiName());
      assertEquals("1.3", overview.apiVersion());
      assertEquals(count, overview.operations().size());
      assertEquals(ORDER_OPERATIONS, overview.operations());
   }

   @Then("la génération part du contrat d'Order API 1.3")
   public void theGenerationStartsFromTheChosenContract() {
      generateExamples.handle(new GenerateExamples(PROPOSAL, PAYMENTS_TEAM, chosen));
      ProposalReview review = new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(new ProposalId(PROPOSAL), PAYMENTS_TEAM));
      assertEquals(ORDER_API, review.subject().api());
      assertEquals(ORDER_OPERATIONS, review.items().stream().map(item -> item.key().operation()).distinct().toList());
   }

   // S2_Karim apprend que Microcks est indisponible et garde ses autres contrats
   @Given("Microcks arrêté")
   public void microcksStopped() {
      microcks.importApi(ORDER_API, ORDER_CONTRACT_IN_MICROCKS);
      microcks.stop();
      contractReader.prepare(ORDER_CONTRACT_FILE.name(),
            ContractMother.restContract(ORDER_API.displayName(), ORDER_OPERATIONS));
   }

   @When("Karim liste les contrats")
   public void karimListsTheContracts() {
      try {
         listImportedApis.handle(new ListImportedApis());
      } catch (RuntimeException refusal) {
         listingRefusal = refusal;
      }
   }

   @Then("Foundry signale Microcks indisponible")
   public void foundryReportsMicrocksUnavailable() {
      assertInstanceOf(MicrocksUnavailable.class, listingRefusal, "la liste des API de Microcks est refusée");
   }

   @Then("le contrat d'Order API 1.3 chargé depuis un fichier reste utilisable")
   public void theUploadedContractStaysUsable() {
      ContractOverview uploaded = inspectContract.handle(new InspectContract(ORDER_CONTRACT_FILE));
      assertEquals(ORDER_OPERATIONS, uploaded.operations());
   }
}
