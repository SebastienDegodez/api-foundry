package io.github.qa.foundry.application.feature.valueresolution;

import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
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
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.math.BigInteger;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Bindings of value-resolution.feature: Karim's team space with an in-memory
 * team folder, generating through the GenerateExamples use case and reading
 * each example's values and their origins in the proposal review
 * (RetrieveProposal). Scenario names start with their number (S1_…S4_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ValueResolutionSteps {
   private static final TeamSpaceId KARIM_TEAM = new TeamSpaceId("orders-team");
   private static final String GENERATED = "generators.format v1";
   private static final Map<String, ExamplesMode> MODES = Map.of("champs obligatoires seuls",
         ExamplesMode.REQUIRED_ONLY, "complet", ExamplesMode.COMPLETE);
   private static final Map<String, String> ORIGINS = Map.of("contrat", "contract");
   private static final Map<String, List<String>> REPORTS = Map.of("rien", List.of(), "{} faute de champ obligatoire",
         List.of("NoRequiredField"));
   private static final String NONE = "aucun";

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

   @Given("^l'équipe de Karim a la graine (\\d+)$")
   public void karimsTeamHasTheSeed(String seed) {
      teamFolder.configure(KARIM_TEAM, seed);
   }

   @Given("^l'équipe de Karim a la graine (\\d+) et le mode « ([^»]+) »$")
   public void karimsTeamHasTheSeedAndMode(String seed, String mode) {
      teamFolder.configure(KARIM_TEAM, seed, MODES.get(mode));
   }

   // S1_Karim obtient le prix déclaré par le contrat plutôt qu'un prix généré
   @Given("^l'API Pastry 2.0 où « lire une pâtisserie » répond un « price » d'exemple ([\\d.]+), compris entre ([\\d.]+) et ([\\d.]+)$")
   public void apiPastryWhosePriceDeclaresAnExample(String example, String minimum, String maximum) {
      prepare(ValueContracts.pastry(example, minimum, maximum, List.of()));
   }

   // S1 — the dictionary half of AC-01 (story #55 makes rank 3 real)
   @Given("^le dictionnaire « ([^»]+) » de l'équipe de Karim donne ([\\d.]+) pour « ([^»]+) »$")
   public void karimsTeamDictionaryGivesTheValueFor(String dictionary, String value, String field) {
      teamFolder.addDictionary(KARIM_TEAM, dictionary, field, List.of(value));
   }

   @When("Karim génère")
   public void karimGenerates() {
      review = generate("value-resolution-1");
   }

   @Then("^« ([^»]+) » vaut ([\\d.]+) dans l'exemple de « ([^»]+) »$")
   public void theFieldIsWorthInTheExampleOf(String field, String value, String operation) {
      assertEquals(value, responseValue(ValueContracts.operation(operation), field).value());
   }

   @Then("^l'origine affichée de « ([^»]+) » est « ([^»]+) »$")
   public void theShownOriginOfTheFieldIs(String field, String origin) {
      assertEquals(ORIGINS.get(origin), responseValue(ValueContracts.READ_PASTRY, field).origin());
   }

   // S2_Karim obtient sans IA un email example.com et un IBAN à clé valide
   @Given("^l'Order API 1.3 où « créer une commande » reçoit « customer.email » au format email et « payment.iban », sans exemple$")
   public void orderApiWithAnEmailAndAnIbanWithoutExample() {
      prepare(ValueContracts.order());
   }

   @Then("^« ([^»]+) » est une adresse du domaine example.com$")
   public void theFieldIsAnAddressOfExampleCom(String field) {
      String email = text(orderValue(field));
      assertTrue(email.matches("[a-z0-9.-]+@example\\.com"), email);
   }

   @Then("^« ([^»]+) » est un IBAN dont la clé de contrôle mod 97 est valide$")
   public void theFieldIsAnIbanWithAValidKey(String field) {
      String iban = text(orderValue(field)).replace(" ", "");
      assertTrue(iban.matches("[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}"), iban);
      String rearranged = iban.substring(4) + iban.substring(0, 4);
      StringBuilder digits = new StringBuilder();
      rearranged.chars().forEach(character -> digits.append(Character.getNumericValue(character)));
      assertEquals(BigInteger.ONE, new BigInteger(digits.toString()).mod(BigInteger.valueOf(97)), iban);
   }

   @Then("^l'origine de « ([^»]+) » et de « ([^»]+) » cite « ([^»]+) »$")
   public void theOriginsOfBothFieldsCite(String first, String second, String origin) {
      assertEquals(origin, orderValue(first).origin());
      assertEquals(origin, orderValue(second).origin());
   }

   // S3_Karim obtient des exemples minimaux ou complets selon le mode choisi
   @Given("^l'API Pastry 2.0 où les champs obligatoires de la pâtisserie sont « ([^»]+) » parmi name, price, description, size et status$")
   public void apiPastryWithTheRequiredFields(String required) {
      prepare(ValueContracts.pastry("4.4", "0.01", "999.99", names(required)));
   }

   @Then("^chaque exemple de pâtisserie contient exactement les champs « ([^»]+) »$")
   public void eachPastryExampleHoldsExactlyTheFields(String fields) {
      List<String> expected = names(fields);
      pastryBodies().forEach(body -> assertEquals(expected, fieldsOf(body.item(), body.root()), body.toString()));
   }

   @Then("^le rapport signale « ([^»]+) »$")
   public void theReportShows(String report) {
      List<String> expected = REPORTS.get(report);
      pastryBodies().forEach(body -> assertEquals(expected,
            body.item().notes().stream().filter(note -> note.path().equals(body.root())).map(ItemNote::reason).toList(),
            body.toString()));
   }

   // S4_Karim retrouve les mêmes valeurs générées avec la graine 4211 inchangée
   @When("Karim relance la génération")
   public void karimGeneratesAgain() {
      previousReview = generate("value-resolution-1");
      review = generate("value-resolution-2");
   }

   @Then("chaque valeur générée est identique au run précédent")
   public void eachGeneratedValueIsIdenticalToThePreviousRun() {
      List<ValueProvenance> previous = generatedValues(previousReview);
      assertFalse(previous.isEmpty(), "le run précédent a généré des valeurs");
      assertEquals(previous, generatedValues(review));
   }

   private void prepare(RestContract restContract) {
      contract = restContract;
      contractReader.prepare(ValueContracts.document(contract).name(), contract);
   }

   private ProposalReview generate(String proposalId) {
      generateExamples.handle(new GenerateExamples(proposalId, KARIM_TEAM, ValueContracts.document(contract)));
      return retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), KARIM_TEAM));
   }

   private ProposalReview.Item item(OperationKey operation) {
      return review.items().stream().filter(item -> item.key().operation().equals(operation)).findFirst()
            .orElseThrow(() -> new AssertionError("aucun exemple pour " + operation.value()));
   }

   private ValueProvenance responseValue(OperationKey operation, String field) {
      return value(item(operation), "response.body." + field);
   }

   private ValueProvenance orderValue(String field) {
      return value(item(ValueContracts.CREATE_ORDER), "request.body." + field);
   }

   private static ValueProvenance value(ProposalReview.Item item, String path) {
      Optional<ValueProvenance> value = item.values().stream().filter(traced -> traced.path().equals(path)).findFirst();
      return value.orElseThrow(() -> new AssertionError("aucune valeur en " + path + " : " + item.values()));
   }

   private static String text(ValueProvenance value) {
      String json = value.value();
      assertTrue(json.startsWith("\"") && json.endsWith("\""), "une chaîne JSON : " + json);
      return json.substring(1, json.length() - 1);
   }

   private static List<String> names(String list) {
      return NONE.equals(list) ? List.of() : Arrays.stream(list.split(",")).map(String::trim).toList();
   }

   /**
    * The pastry bodies of the examples: each item's request and response bodies.
    */
   private Stream<PastryBody> pastryBodies() {
      return Stream.of(new PastryBody(item(ValueContracts.READ_PASTRY), "response.body"),
            new PastryBody(item(ValueContracts.UPDATE_PASTRY), "request.body"),
            new PastryBody(item(ValueContracts.UPDATE_PASTRY), "response.body"));
   }

   /** The names of the fields traced directly under a body, in their order. */
   private static List<String> fieldsOf(ProposalReview.Item item, String root) {
      String prefix = root + ".";
      return item.values().stream().map(ValueProvenance::path).filter(path -> path.startsWith(prefix))
            .map(path -> path.substring(prefix.length()).split("[.\\[]")[0]).distinct()
            .filter(ValueContracts.PASTRY_FIELDS::contains).toList();
   }

   private static List<ValueProvenance> generatedValues(ProposalReview generation) {
      return generation.items().stream().flatMap(item -> item.values().stream())
            .filter(value -> GENERATED.equals(value.origin())).toList();
   }

   private record PastryBody(ProposalReview.Item item, String root) {
   }
}
