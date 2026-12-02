package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchive;
import io.github.qa.foundry.application.proposal.query.DownloadExamplesArchiveHandler;
import io.github.qa.foundry.application.proposal.query.ExamplesArchive;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.ApprovalRefused;
import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.ArchiveUnavailable;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;

/**
 * Bindings of nominal-examples-zip.feature: every scenario enters through the
 * use cases of Test design and Proposal and decision, with in-memory doubles of
 * their gateways. Scenario names start with their number (S1_…S4_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class NominalExamplesSteps {
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final String PROPOSAL = "proposal-1";
   private static final String NOMINAL_ITEM = "nominal";

   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryTeamFolder teamFolder = seededTeamFolder();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, new FixedApiExamplesWriter(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final InspectContractHandler inspectContract = new InspectContractHandler(contractReader);
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, proposals::save,
         DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()));
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final DownloadExamplesArchiveHandler downloadArchive = new DownloadExamplesArchiveHandler(proposals,
         new FixedArchiveWriter());

   private ContractDocument contract;
   private List<OperationKey> contractOperations;
   private ProposalReview reviewBeforeApproval;
   private RuntimeException downloadBeforeApproval;
   private ExamplesArchive archive;
   private ApprovalRefused approvalRefusal;
   private ContractOverview overview;
   private ContractNotSupported loadingRefusal;

   // S1_Karim obtient un exemple nominal pour chaque opération du contrat
   @Given("^le contrat « ([^»]+) » de (\\d+) opérations :$")
   public void aRestContract(String contractName, int operationCount, DataTable operations) {
      prepareContract(contractName, operations.asMaps().stream().map(row -> row.get("opération")).toList());
      assertEquals(operationCount, contractOperations.size(), "le contrat du scénario compte ses opérations");
   }

   @When("Karim génère les exemples")
   public void karimGeneratesTheExamples() {
      generateExamples.handle(new GenerateExamples(PROPOSAL, TEAM_SPACE, contract));
   }

   @Then("chaque opération reçoit un exemple nominal conforme à son schéma de réponse")
   public void eachOperationReceivesOneNominalExample() {
      // The conformance of each example to its response schema needs the real
      // contract reader and writer:
      // NominalExamplesApiIT in foundry-app proves it on the API Pastry 2.0 reference
      // contract.
      ProposalReview review = currentReview();
      assertNotNull(review, "la proposition des exemples générés est consultable");
      List<ReviewItemKey> expected = contractOperations.stream()
            .map(operation -> new ReviewItemKey(operation, new ItemName(NOMINAL_ITEM))).toList();
      assertEquals(expected, review.items().stream().map(ProposalReview.Item::key).toList());
   }

   @Then("^chaque exemple porte la technique « ([^»]+) »$")
   public void eachExampleCarriesTheTechnique(String technique) {
      ProposalReview review = currentReview();
      assertNotNull(review, "la proposition des exemples générés est consultable");
      assertFalse(review.items().isEmpty(), "la proposition contient des exemples");
      review.items().forEach(item -> assertEquals(technique, item.technique(), item.key().toString()));
   }

   // S2_Karim télécharge l'archive des exemples une fois la proposition approuvée
   // S3_Karim est refusé quand il approuve alors qu'un exemple attend une décision
   @Given("^une proposition d'exemples du contrat « ([^»]+) » où :$")
   public void aProposalWithDecisions(String contractName, DataTable decisions) {
      List<Map<String, String>> rows = decisions.asMaps();
      prepareContract(contractName, rows.stream().map(row -> row.get("opération")).toList());
      generateExamples.handle(new GenerateExamples(PROPOSAL, TEAM_SPACE, contract));
      rows.stream().filter(row -> "acceptée".equals(row.get("décision")))
            .map(row -> ContractMother.operation(row.get("opération")))
            .forEach(operation -> acceptItem.handle(new AcceptItem(proposalId(), TEAM_SPACE,
                  new ReviewItemKey(operation, new ItemName(NOMINAL_ITEM)), new Reviewer("Claire"))));
   }

   @When("Karim approuve puis télécharge les exemples")
   public void karimApprovesThenDownloads() {
      reviewBeforeApproval = currentReview();
      try {
         downloadArchive.handle(new DownloadExamplesArchive(proposalId(), TEAM_SPACE));
      } catch (ArchiveUnavailable refusal) {
         downloadBeforeApproval = refusal;
      }
      approveProposal.handle(new ApproveProposal(proposalId(), TEAM_SPACE));
      archive = downloadArchive.handle(new DownloadExamplesArchive(proposalId(), TEAM_SPACE));
   }

   @Then("^l'archive « ([^»]+) » contient un fichier APIExamples « ([^»]+) » valide contre le schéma v1alpha1$")
   public void theArchiveHoldsTheExamplesFile(String archiveName, String entry) {
      // The v1alpha1 validity of the written file needs the real writer:
      // NominalExamplesApiIT proves it.
      assertNotNull(archive, "l'archive de la proposition approuvée est téléchargée");
      assertEquals(new ArchiveName(archiveName), archive.archiveName());
      assertEquals(List.of(entry), archive.entries());
   }

   @Then("avant l'approbation, aucun téléchargement n'est proposé")
   public void noDownloadBeforeApproval() {
      assertNotNull(reviewBeforeApproval, "la proposition est consultable avant l'approbation");
      assertFalse(reviewBeforeApproval.approved(), "la proposition n'est pas approuvée");
      assertInstanceOf(ArchiveUnavailable.class, downloadBeforeApproval,
            "le téléchargement est refusé avant l'approbation");
   }

   @When("Karim approuve la proposition")
   public void karimApproves() {
      try {
         approveProposal.handle(new ApproveProposal(proposalId(), TEAM_SPACE));
      } catch (ApprovalRefused refusal) {
         approvalRefusal = refusal;
      }
   }

   @Then("^l'approbation est refusée avec la raison « (\\d+) exemples? en attente »$")
   public void theApprovalIsRefused(int pendingCount) {
      assertNotNull(approvalRefusal, "l'approbation est refusée");
      assertEquals(pendingCount, approvalRefusal.pendingCount());
   }

   @Then("aucun ZIP n'est proposé")
   public void noArchiveIsOffered() {
      assertThrows(ArchiveUnavailable.class,
            () -> downloadArchive.handle(new DownloadExamplesArchive(proposalId(), TEAM_SPACE)));
   }

   // S4_Karim est refusé quand il charge un contrat qui n'est pas REST
   @Given("^le contrat ([^«]+) « ([^»]+) »$")
   public void aNonRestContract(String contractKind, String documentName) {
      contract = new ContractDocument(documentName, contractKind);
      contractReader.declareNonRest(documentName);
   }

   @When("Karim le charge")
   public void karimLoadsIt() {
      try {
         overview = inspectContract.handle(new InspectContract(contract));
      } catch (ContractNotSupported refusal) {
         loadingRefusal = refusal;
      }
   }

   @Then("le chargement est refusé avec un message qui cite les contrats REST pris en charge")
   public void theLoadingIsRefused() {
      // The message text lives in the message files of foundry-app:
      // NominalExamplesApiIT asserts it.
      assertNotNull(loadingRefusal, "le chargement est refusé");
      assertEquals(contract.name(), loadingRefusal.documentName());
      assertTrue(overview == null, "aucun contrat n'est chargé");
   }

   private void prepareContract(String contractName, List<String> operationNames) {
      contractOperations = operationNames.stream().map(ContractMother::operation).toList();
      contract = ContractMother.document(contractName);
      contractReader.prepare(contract.name(), ContractMother.restContract(contractName, contractOperations));
   }

   private ProposalReview currentReview() {
      return retrieveProposal.handle(new RetrieveProposal(proposalId(), TEAM_SPACE));
   }

   private static ProposalId proposalId() {
      return new ProposalId(PROPOSAL);
   }

   /**
    * The team space of these scenarios has a seed: no outcome of story #23 depends
    * on its value.
    */
   private static InMemoryTeamFolder seededTeamFolder() {
      InMemoryTeamFolder folder = new InMemoryTeamFolder();
      folder.configure(TEAM_SPACE, "4211");
      return folder;
   }
}
