package io.github.qa.foundry.application.feature.teamspace;

import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeed;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSeedHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.DictionaryList;
import io.github.qa.foundry.application.teamcontext.query.ListDictionaries;
import io.github.qa.foundry.application.teamcontext.query.ListDictionariesHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.shared.Seed;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SeedMissing;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.stream.Collectors;

/**
 * Bindings of team-space.feature: two team spaces on one instance, each with
 * its in-memory team folder, entering through the use cases of Team context and
 * Test design. Scenario names start with their number (S1_…S3_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class TeamSpaceSteps {
   private static final String PASTRY = "API Pastry 2.0";
   private static final List<String> PASTRY_OPERATIONS = List.of("lister les pâtisseries", "lire une pâtisserie",
         "modifier une pâtisserie");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final RetrieveGenerationSeedHandler retrieveSeed = new RetrieveGenerationSeedHandler(teamFolder);
   private final ListDictionariesHandler listDictionaries = new ListDictionariesHandler(teamFolder);
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, new ExamplesEchoWriter(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private DictionaryList listed;
   private TeamSpaceId generatingSpace;
   private List<String> firstFiles;
   private List<String> secondFiles;
   private RuntimeException generationRefusal;

   // S1_Un membre de claims-team ne voit pas le dictionnaire de payments-team
   @Given("^le dictionnaire « ([^»]+) » dans l'espace « ([^»]+) »$")
   public void aDictionaryInTeamSpace(String dictionary, String teamSpace) {
      teamFolder.addDictionary(new TeamSpaceId(teamSpace), dictionary);
   }

   @Given("^l'espace « ([^»]+) » sur la même instance$")
   public void anotherTeamSpaceOnTheSameInstance(String teamSpace) {
      teamFolder.configure(new TeamSpaceId(teamSpace), "1");
   }

   @When("^un membre de « ([^»]+) » liste ses dictionnaires$")
   public void aMemberListsTheirDictionaries(String teamSpace) {
      listed = listDictionaries.handle(new ListDictionaries(new TeamSpaceId(teamSpace)));
   }

   @Then("^le dictionnaire « ([^»]+) » n'apparaît pas$")
   public void theDictionaryDoesNotAppear(String dictionary) {
      assertNotNull(listed, "la liste des dictionnaires est lue");
      assertFalse(listed.names().contains(dictionary), dictionary + " est invisible : " + listed.names());
   }

   @Then("^un membre de « ([^»]+) » voit le dictionnaire « ([^»]+) »$")
   public void aMemberSeesTheDictionary(String teamSpace, String dictionary) {
      DictionaryList own = listDictionaries.handle(new ListDictionaries(new TeamSpaceId(teamSpace)));
      assertEquals(List.of(dictionary), own.names());
   }

   // S2_Karim obtient des fichiers identiques en générant deux fois avec la graine
   // 4211
   @Given("^la graine (\\d+) dans la configuration de « ([^»]+) »$")
   public void theSeedInTheConfiguration(String seed, String teamSpace) {
      teamFolder.configure(new TeamSpaceId(teamSpace), seed);
   }

   @When("^Karim génère deux fois les exemples d'API Pastry 2.0 dans « ([^»]+) »$")
   public void karimGeneratesTwice(String teamSpace) {
      generatingSpace = new TeamSpaceId(teamSpace);
      firstFiles = generatedFiles("generation-1");
      secondFiles = generatedFiles("generation-2");
   }

   @Then("les deux jeux de fichiers sont identiques octet pour octet")
   public void bothFileSetsAreIdenticalByteForByte() {
      assertFalse(firstFiles.isEmpty(), "la génération écrit des fichiers");
      assertEquals(firstFiles.size(), secondFiles.size());
      for (int file = 0; file < firstFiles.size(); file++) {
         assertArrayEquals(firstFiles.get(file).getBytes(StandardCharsets.UTF_8),
               secondFiles.get(file).getBytes(StandardCharsets.UTF_8));
      }
   }

   @Then("^la graine retenue pour la génération est (\\d+)$")
   public void theSeedOfTheGenerationIs(String seed) {
      assertEquals(new Seed(seed), retrieveSeed.handle(new RetrieveGenerationSeed(generatingSpace)).seed());
   }

   // S3_Karim est refusé quand il génère sans graine dans la configuration
   @Given("^une configuration de « ([^»]+) » sans graine$")
   public void aConfigurationWithoutSeed(String teamSpace) {
      teamFolder.configureWithoutSeed(new TeamSpaceId(teamSpace));
   }

   @When("^Karim génère les exemples d'API Pastry 2.0 dans « ([^»]+) »$")
   public void karimGenerates(String teamSpace) {
      generatingSpace = new TeamSpaceId(teamSpace);
      try {
         generate("generation-refused");
      } catch (RuntimeException refusal) {
         generationRefusal = refusal;
      }
   }

   @Then("la génération est refusée")
   public void theGenerationIsRefused() {
      assertInstanceOf(SeedMissing.class, generationRefusal, "la génération est refusée faute de graine");
      RuntimeException absent = null;
      try {
         retrieveProposal.handle(new RetrieveProposal(new ProposalId("generation-refused"), generatingSpace));
      } catch (ProposalNotFound notFound) {
         absent = notFound;
      }
      assertNotNull(absent, "aucune proposition n'est soumise");
   }

   @Then("^le refus nomme le fichier « ([^»]+) » et la clé manquante « ([^»]+) »$")
   public void theRefusalNamesTheFileAndKey(String file, String key) {
      SeedMissing refusal = assertInstanceOf(SeedMissing.class, generationRefusal);
      assertEquals(file, refusal.file());
      assertEquals(key, refusal.key());
   }

   private List<String> generatedFiles(String proposalId) {
      generate(proposalId);
      return retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), generatingSpace)).files().stream()
            .map(file -> file.path() + "\n" + file.content()).collect(Collectors.toList());
   }

   private void generate(String proposalId) {
      ContractDocument contract = ContractMother.document(PASTRY);
      contractReader.prepare(contract.name(),
            ContractMother.restContract(PASTRY, PASTRY_OPERATIONS.stream().map(ContractMother::operation).toList()));
      generateExamples.handle(new GenerateExamples(proposalId, generatingSpace, contract));
   }
}
