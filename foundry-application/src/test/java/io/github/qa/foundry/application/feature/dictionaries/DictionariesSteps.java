package io.github.qa.foundry.application.feature.dictionaries;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.stream.IntStream;

/**
 * Bindings of dictionaries.feature: Claire's team space with an in-memory team
 * folder holding her dictionaries, generating through the GenerateExamples use
 * case and reading the values, their origins and the proposal's notes in the
 * review (RetrieveProposal). The CSV and YAML files themselves are read by the
 * foundry-infrastructure and foundry-app tests. Scenario names start with their
 * number (S1_…S3_) so that {@code -Dcucumber.filter.name="^S1_"} runs one.
 */
public class DictionariesSteps {
   private static final TeamSpaceId CLAIRE_TEAM = new TeamSpaceId("payments-team");
   private static final String UNUSED_DICTIONARY = "UnusedDictionary";
   private static final Map<String, String> ORIGINS = Map.of("dictionnaire pastry-names.csv",
         "dictionary pastry-names.csv");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, (api, examples) -> api.displayName(),
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private RestContract contract;
   private ProposalReview review;
   private ProposalReview previousReview;

   @Given("^l'équipe de Claire a la graine (\\d+) pour ses dictionnaires$")
   public void clairesTeamHasTheSeed(String seed) {
      teamFolder.configure(CLAIRE_TEAM, seed);
   }

   @Given("^son dictionnaire « ([^»]+) » vise le champ « ([^»]+) » avec (?!\\d+ numéros)(.+)$")
   public void herDictionaryTargetsTheFieldWith(String dictionary, String field, String values) {
      teamFolder.addDictionary(CLAIRE_TEAM, dictionary, field, names(values));
   }

   @Given("^son dictionnaire « ([^»]+) » vise le champ « ([^»]+) » avec (\\d+) numéros de TVA$")
   public void herDictionaryTargetsTheFieldWithVatNumbers(String dictionary, String field, int count) {
      teamFolder.addDictionary(CLAIRE_TEAM, dictionary, field, IntStream.rangeClosed(1, count)
            .mapToObj(number -> String.format("FR%02d%09d", number, 404833048L)).toList());
   }

   // S1_Claire obtient des noms de pâtisserie tirés de pastry-names.csv
   @Given("^l'API Pastry 2.0 où « lire une pâtisserie » répond un « name » sans exemple$")
   public void apiPastryWhoseNameDeclaresNoExample() {
      prepare(DictionaryContracts.pastryWithoutNameExample());
   }

   @When("Claire génère")
   public void claireGenerates() {
      review = generate("dictionaries-1");
   }

   @Then("^« ([^»]+) » vaut (.+) ou ([^ ]+) dans l'exemple de « ([^»]+) »$")
   public void theFieldIsOneOfInTheExampleOf(String field, String some, String last, String operation) {
      List<String> expected = names(some + ", " + last);
      String name = text(responseValue(DictionaryContracts.operation(operation), field));
      assertTrue(expected.contains(name), name + " parmi " + expected);
   }

   @Then("^l'origine de « ([^»]+) » est « ([^»]+) »$")
   public void theOriginOfTheFieldIs(String field, String origin) {
      assertEquals(ORIGINS.get(origin), responseValue(DictionaryContracts.READ_PASTRY, field).origin());
   }

   // S2_Claire obtient le code postal 59140 à la génération qui suit son ajout
   @Given("^l'Order API 1.3 où « créer une commande » reçoit un « customer.postalCode » sans exemple$")
   public void orderApiWhosePostalCodeDeclaresNoExample() {
      prepare(DictionaryContracts.order());
   }

   @Given("Claire a déjà généré une fois")
   public void claireHasGeneratedOnce() {
      previousReview = generate("dictionaries-1");
   }

   @When("^l'équipe remplace (\\S+) par (\\S+) dans « ([^»]+) » et Claire relance la génération$")
   public void theTeamReplacesTheValueAndClaireGeneratesAgain(String before, String after, String dictionary) {
      teamFolder.replaceDictionaryValue(CLAIRE_TEAM, dictionary, before, after);
      review = generate("dictionaries-2");
   }

   @Then("^« ([^»]+) » passe de (\\S+) à (\\S+) dans l'exemple de « ([^»]+) »$")
   public void theFieldChangesFromToInTheExampleOf(String field, String before, String after, String operation) {
      OperationKey key = DictionaryContracts.operation(operation);
      assertEquals(before, text(value(item(previousReview, key), "request.body." + field)));
      assertEquals(after, text(value(item(review, key), "request.body." + field)));
   }

   // S3_Claire voit vat-numbers.yaml signalé inutilisé
   @Given("^l'Order API 1.3, sans champ « vatNumber »$")
   public void orderApiWithoutVatNumber() {
      prepare(DictionaryContracts.order());
   }

   @Then("^(\\d+) dictionnaire est signalé inutilisé$")
   public void dictionariesAreReportedUnused(int count) {
      assertEquals(count, unusedDictionaries().size(), review.notes().toString());
   }

   @Then("^« ([^»]+) » est signalé inutilisé avec le champ visé « ([^»]+) »$")
   public void theDictionaryIsReportedUnusedWithItsField(String dictionary, String field) {
      assertEquals(List.of(List.of(dictionary, field)),
            unusedDictionaries().stream().map(ProposalNote::parameters).toList());
   }

   private void prepare(RestContract restContract) {
      contract = restContract;
      contractReader.prepare(DictionaryContracts.document(contract).name(), contract);
   }

   private ProposalReview generate(String proposalId) {
      generateExamples.handle(new GenerateExamples(proposalId, CLAIRE_TEAM, DictionaryContracts.document(contract)));
      return retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), CLAIRE_TEAM));
   }

   private List<ProposalNote> unusedDictionaries() {
      return review.notes().stream().filter(note -> UNUSED_DICTIONARY.equals(note.reason())).toList();
   }

   private ValueProvenance responseValue(OperationKey operation, String field) {
      return value(item(review, operation), "response.body." + field);
   }

   private static ProposalReview.Item item(ProposalReview generation, OperationKey operation) {
      return generation.items().stream().filter(item -> item.key().operation().equals(operation)).findFirst()
            .orElseThrow(() -> new AssertionError("aucun exemple pour " + operation.value()));
   }

   private static ValueProvenance value(ProposalReview.Item item, String path) {
      return item.values().stream().filter(traced -> traced.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + item.values()));
   }

   private static String text(ValueProvenance value) {
      String json = value.value();
      assertTrue(json.startsWith("\"") && json.endsWith("\""), "une chaîne JSON : " + json);
      return json.substring(1, json.length() - 1);
   }

   private static List<String> names(String list) {
      return Arrays.stream(list.split(",")).map(String::trim).toList();
   }
}
