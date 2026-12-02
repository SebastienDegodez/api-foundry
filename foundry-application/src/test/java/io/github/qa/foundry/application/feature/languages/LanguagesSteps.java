package io.github.qa.foundry.application.feature.languages;

import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.FixedApiExamplesWriter;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.proposal.command.AcceptItem;
import io.github.qa.foundry.application.proposal.command.AcceptItemHandler;
import io.github.qa.foundry.application.feature.decisionjournal.FixedDecisionClock;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryDecisionJournal;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.proposal.command.ApproveProposal;
import io.github.qa.foundry.application.proposal.command.ApproveProposalHandler;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescription;
import io.github.qa.foundry.application.proposal.query.PreparePullRequestDescriptionHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.PullRequestDescription;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.ApprovalRefused;
import io.github.qa.foundry.domain.proposal.ItemName;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;

/**
 * Bindings of languages.feature: every scenario enters through the use cases of
 * Test design and Proposal and decision, with in-memory doubles of their
 * gateways. The text a person reads lives in the message files of foundry-app:
 * LanguagesApiIT and LanguagesJourneyIT assert it in French and in English.
 */
public class LanguagesSteps {
   private static final List<String> PASTRY_OPERATIONS = List.of("lister les pâtisseries", "lire une pâtisserie",
         "modifier une pâtisserie");
   private static final Map<String, String> LANGUAGE_TAGS = Map.of("français", "fr", "anglais", "en");
   private static final Map<String, Language> LANGUAGES = Map.of("français", Language.FRENCH, "anglais",
         Language.ENGLISH);

   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryPullRequestLanguages pullRequestLanguages = new InMemoryPullRequestLanguages();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, new FixedApiExamplesWriter(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final AcceptItemHandler acceptItem = new AcceptItemHandler(proposals, proposals::save,
         new InMemoryDecisionJournal(), new FixedDecisionClock());
   private final ApproveProposalHandler approveProposal = new ApproveProposalHandler(proposals, proposals::save,
         DeliveryGates.gate(DeliveryGates.KEEP_FILES, new ScriptedDeliveryChecks()));
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private final PreparePullRequestDescriptionHandler preparePullRequestDescription = new PreparePullRequestDescriptionHandler(
         proposals, DeliveryGates.descriptions(pullRequestLanguages));

   private TeamSpaceId teamSpace = new TeamSpaceId("default");
   private ContractDocument contract;
   private Language karim;
   private Language claire;
   private PullRequestDescription description;
   private ApprovalRefused refusal;
   private int shownPendingCount;
   private ProposalReview generatedInEnglish;
   private ProposalReview generatedInFrench;

   // S1_Karim prépare une description de PR dans la langue de son équipe
   @Given("^l'espace « ([^»]+) » réglé en (français|anglais)$")
   public void aTeamSpaceSetTo(String teamSpaceName, String language) {
      teamSpace = new TeamSpaceId(teamSpaceName);
      pullRequestLanguages.set(teamSpace, chosen(language));
   }

   @Given("^une proposition d'exemples du contrat « ([^»]+) » dans l'espace « ([^»]+) »$")
   public void aProposalOf(String contractName, String teamSpaceName) {
      prepareContract(contractName);
      generate("proposal-1", new TeamSpaceId(teamSpaceName));
   }

   @Given("^Karim a choisi l'(anglais|français)$")
   public void karimChose(String language) {
      karim = chosen(language);
   }

   @When("Karim prépare une description de PR")
   public void karimPreparesAPullRequestDescription() {
      // Karim's language is no input of the query: the team space's is.
      description = preparePullRequestDescription
            .handle(new PreparePullRequestDescription(new ProposalId("proposal-1"), teamSpace));
   }

   @Then("^la description est en (français|anglais) quelle que soit la langue de Karim$")
   public void theDescriptionIsIn(String language) {
      assertNotNull(description, "la description de PR est préparée");
      assertEquals(LANGUAGES.get(language), description.language());
      assertEquals(Language.ENGLISH, karim, "Karim lit Foundry en anglais");
   }

   @Then("^elle cite le fichier « ([^»]+) » sans le traduire$")
   public void itCitesTheFile(String path) {
      assertNotNull(description, "la description de PR est préparée");
      assertEquals(List.of(path), description.filePaths());
   }

   // S2_Claire et Karim lisent le même message chacun dans sa langue
   @Given("^Claire a choisi le (français|anglais) et Karim l'(anglais|français)$")
   public void claireAndKarimChose(String claireLanguage, String karimLanguage) {
      claire = chosen(claireLanguage);
      karim = chosen(karimLanguage);
   }

   @When("^le même message, « (\\d+) exemples? en attente » à l'approbation, est affiché à chacun$")
   public void theSameMessageIsShownToEach(int pendingCount) {
      shownPendingCount = pendingCount;
      prepareContract("API Pastry 2.0");
      generate("proposal-2", teamSpace);
      List<OperationKey> operations = PASTRY_OPERATIONS.stream().map(ContractMother::operation).toList();
      operations.subList(0, operations.size() - pendingCount)
            .forEach(operation -> acceptItem.handle(new AcceptItem(new ProposalId("proposal-2"), teamSpace,
                  new ReviewItemKey(operation, new ItemName("nominal")), new Reviewer("Claire"))));
      try {
         approveProposal.handle(new ApproveProposal(new ProposalId("proposal-2"), teamSpace));
      } catch (ApprovalRefused refused) {
         refusal = refused;
      }
   }

   @Then("^Claire le lit en (français|anglais)$")
   public void claireReadsItIn(String language) {
      // The core gives one reason and its parameters to everyone; the entry point
      // writes it in each person's language (LanguagesApiIT asserts both texts).
      assertNotNull(refusal, "l'approbation est refusée");
      assertEquals(shownPendingCount, refusal.pendingCount());
      assertEquals(LANGUAGES.get(language), claire);
   }

   @Then("^Karim le lit en (français|anglais)$")
   public void karimReadsItIn(String language) {
      assertNotNull(refusal, "l'approbation est refusée");
      assertEquals(LANGUAGES.get(language), karim);
   }

   // S3_Les artefacts générés en anglais puis en français sont identiques
   @Given("^le contrat « ([^»]+) »$")
   public void theContract(String contractName) {
      prepareContract(contractName);
   }

   @When("Claire génère les exemples en anglais puis en français")
   public void claireGeneratesInEnglishThenFrench() {
      // Generation takes no language: Claire's choice changes nothing it reads.
      // LanguagesApiIT compares the files written by the real writer.
      claire = chosen("anglais");
      generatedInEnglish = generate("proposal-en");
      claire = chosen("français");
      generatedInFrench = generate("proposal-fr");
   }

   @Then("les fichiers APIExamples sont identiques")
   public void theApiExamplesFilesAreIdentical() {
      assertNotNull(generatedInEnglish, "les exemples sont générés en anglais");
      assertNotNull(generatedInFrench, "les exemples sont générés en français");
      List<ProposedFile> english = generatedInEnglish.files();
      assertEquals(english, generatedInFrench.files());
   }

   private ProposalReview generate(String proposalId) {
      generate(proposalId, teamSpace);
      return retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), teamSpace));
   }

   private void prepareContract(String contractName) {
      contract = ContractMother.document(contractName);
      contractReader.prepare(contract.name(), ContractMother.restContract(contractName,
            PASTRY_OPERATIONS.stream().map(ContractMother::operation).toList()));
   }

   private static Language chosen(String language) {
      return Language.preferredAmong(List.of(LANGUAGE_TAGS.get(language)));
   }

   /**
    * Generation needs the team's seed (story #32): every team space here has one.
    */
   private void generate(String proposalId, TeamSpaceId teamSpaceId) {
      teamFolder.configure(teamSpaceId, "4211");
      generateExamples.handle(new GenerateExamples(proposalId, teamSpaceId, contract));
   }
}
