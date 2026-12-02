package io.github.qa.foundry.application.feature.declarederrors;

import io.github.qa.foundry.application.feature.SeededDrawSource;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;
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
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Predicate;
import java.util.regex.Pattern;

/**
 * Bindings of declared-errors.feature: every scenario enters through
 * {@code GenerateExamples} and reads the outcome in the proposal review
 * (technique of each item, notices) and in the examples handed to the
 * APIExamples writer (request values, response status). Scenario names start
 * with their number (S1_…S3_).
 */
public class DeclaredErrorsSteps {
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-declared-errors");
   /** The techniques as the scenarios name them, and as the review shows them. */
   private static final Map<String, String> TECHNIQUES = Map.of("erreur déclarée", "declared-error", "nominal",
         "nominal");
   /**
    * The notices as the scenarios read them, and the reason the core returns; the
    * message files of foundry-app hold the text, asserted by DeclaredErrorsApiIT.
    */
   private static final Map<String, String> NOTICES = Map.of("aucune réponse d'erreur déclarée",
         "NoDeclaredErrorResponse");

   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final RecordingApiExamplesWriter writer = new RecordingApiExamplesWriter();
   private final GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
         new RetrieveGenerationSettingsHandler(seededTeamFolder()), contractReader, writer,
         new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private ContractDocument contract;
   private Example observed;
   private List<Example> observedNegatives;

   // S1_Claire obtient un exemple pour la réponse « non trouvée » déclarée
   @Given("^le contrat « ([^»]+) » dont l'opération « ([^»]+) » déclare une réponse « non trouvée »$")
   public void aContractDeclaringNotFound(String contractName, String operation) {
      prepare(contractName, DeclaredErrorsContracts.withNotFound(contractName, operation));
   }

   @When("Claire génère les exemples")
   public void claireGeneratesTheExamples() {
      generateExamples.handle(new GenerateExamples(PROPOSAL.value(), TEAM_SPACE, contract));
   }

   @Then("^un exemple de « ([^»]+) » reproduit la réponse « non trouvée » avec une valeur absente du contrat$")
   public void anExampleReproducesTheNotFoundResponse(String operation) {
      List<Example> notFound = examplesOf(operation).stream()
            .filter(example -> DeclaredErrorsContracts.NOT_FOUND.equals(example.response().status())).toList();
      assertEquals(1, notFound.size(), "un exemple reproduit la réponse « non trouvée » déclarée");
      observed = notFound.getFirst();
      Map<String, ExampleValue> parameters = new LinkedHashMap<>();
      observed.request().parameters().forEach(parameters::put);
      assertFalse(parameters.isEmpty(), "l'exemple nomme la ressource introuvable");
      parameters.values().forEach(value -> assertNotEquals(DeclaredErrorsContracts.declaredPathValue(operation),
            value.json(), "la valeur de l'exemple est absente du contrat"));
   }

   @Then("^cet exemple porte la technique « ([^»]+) »$")
   public void thisExampleCarriesTheTechnique(String technique) {
      assertNotNull(observed, "l'exemple observé existe");
      assertEquals(TECHNIQUES.get(technique), techniqueOf(observed));
   }

   // S2_Claire obtient un négatif par contrainte du champ obligatoire au format
   // email
   @Given("^le contrat « ([^»]+) » dont l'opération « ([^»]+) » exige « ([^»]+) » au format (\\w+) et déclare une réponse d'erreur de validation$")
   public void aContractRequiringAFormattedField(String contractName, String operation, String fieldPath,
         String format) {
      prepare(contractName,
            DeclaredErrorsContracts.withRequiredFormattedField(contractName, operation, fieldPath, format));
      observedNegatives = new ArrayList<>();
   }

   @Then("^un exemple de « ([^»]+) » viole le format de « ([^»]+) » avec « ([^»]+) »$")
   public void anExampleViolatesTheFormat(String operation, String fieldPath, String value) {
      Pattern member = Pattern
            .compile("\"" + Pattern.quote(leafName(fieldPath)) + "\"\\s*:\\s*\"" + Pattern.quote(value) + "\"");
      observedNegatives.add(only(operation, body -> member.matcher(body).find(),
            "un exemple donne « " + value + " » à « " + fieldPath + " »"));
   }

   @Then("^un exemple de « ([^»]+) » omet « ([^»]+) »$")
   public void anExampleOmitsTheField(String operation, String fieldPath) {
      // The field is omitted while the object that holds it is kept: the other
      // negatives replace or omit that object itself.
      String member = "\"" + leafName(fieldPath) + "\"";
      Pattern parent = Pattern.compile("\"" + Pattern.quote(parentName(fieldPath)) + "\"\\s*:\\s*\\{");
      observedNegatives.add(only(operation, body -> parent.matcher(body).find() && !body.contains(member),
            "un exemple omet « " + fieldPath + " »"));
   }

   @Then("chacun de ces exemples est associé à la réponse d'erreur de validation déclarée")
   public void eachNegativeIsTiedToTheValidationErrorResponse() {
      assertEquals(2, observedNegatives.size(), "les deux exemples négatifs sont observés");
      observedNegatives.forEach(example -> assertEquals(DeclaredErrorsContracts.VALIDATION_ERROR,
            example.response().status(), example.name()));
   }

   // S3_Claire n'obtient aucune erreur inventée pour une opération qui n'en
   // déclare pas
   @Given("^le contrat « ([^»]+) » dont l'opération « ([^»]+) » ne déclare aucune réponse d'erreur$")
   public void aContractWithoutErrorResponse(String contractName, String operation) {
      prepare(contractName, DeclaredErrorsContracts.withoutErrorResponse(contractName, operation));
   }

   @Then("^« ([^»]+) » n'a aucun exemple d'erreur$")
   public void theOperationHasNoErrorExample(String operation) {
      List<Example> examples = examplesOf(operation);
      assertFalse(examples.isEmpty(), "l'opération garde son exemple nominal");
      examples.forEach(example -> assertEquals(TECHNIQUES.get("nominal"), techniqueOf(example), example.name()));
      examples.forEach(example -> assertTrue(example.response().status().startsWith("2"), example.name()));
   }

   @Then("^le rapport signale « ([^»]+) » pour « ([^»]+) »$")
   public void theReportSignals(String notice, String operation) {
      assertEquals(
            List.of(new ProposalReview.Notice(DeclaredErrorsContracts.operation(operation), NOTICES.get(notice))),
            review().notices());
   }

   private void prepare(String contractName, RestContract restContract) {
      contract = DeclaredErrorsContracts.document(contractName);
      contractReader.prepare(contract.name(), restContract);
   }

   private List<Example> examplesOf(String operation) {
      OperationKey key = DeclaredErrorsContracts.operation(operation);
      assertNotNull(writer.written(), "les exemples générés sont écrits");
      return writer.written().stream().filter(example -> example.operation().equals(key)).toList();
   }

   private Example only(String operation, Predicate<String> body, String expectation) {
      List<Example> matching = examplesOf(operation).stream()
            .filter(example -> example.request().body().map(ExampleValue::json).filter(body).isPresent()).toList();
      assertEquals(1, matching.size(), expectation);
      return matching.getFirst();
   }

   private String techniqueOf(Example example) {
      Optional<ProposalReview.Item> item = review().items().stream()
            .filter(candidate -> candidate.key().operation().equals(example.operation())
                  && candidate.key().itemName().value().equals(example.name()))
            .findFirst();
      assertTrue(item.isPresent(), "l'exemple " + example.name() + " est un élément de la proposition");
      return item.get().technique();
   }

   private ProposalReview review() {
      return retrieveProposal.handle(new RetrieveProposal(PROPOSAL, TEAM_SPACE));
   }

   private static String parentName(String fieldPath) {
      String parentPath = fieldPath.substring(0, fieldPath.lastIndexOf('.'));
      return leafName(parentPath);
   }

   private static String leafName(String fieldPath) {
      return fieldPath.substring(fieldPath.lastIndexOf('.') + 1);
   }

   /**
    * The team space of these scenarios has a seed (story #32): no outcome of story
    * #10 depends on its value.
    */
   private static InMemoryTeamFolder seededTeamFolder() {
      InMemoryTeamFolder folder = new InMemoryTeamFolder();
      folder.configure(TEAM_SPACE, "4211");
      return folder;
   }
}
