package io.github.qa.foundry.application.feature.boundariespartitions;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalog;
import io.github.qa.foundry.application.design.query.LoadAlgorithmCatalogHandler;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.design.AlgorithmSource;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import io.github.qa.foundry.domain.design.DesignAlgorithm;
import io.github.qa.foundry.domain.design.DesignedValue;
import io.github.qa.foundry.domain.design.DuplicateAlgorithm;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.Technique;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Collectors;

/**
 * Bindings of boundaries-partitions.feature: the generation scenarios enter
 * through {@code GenerateExamples} with the catalogue Foundry loads at start-up
 * ({@code LoadAlgorithmCatalog}), and read the examples written and the
 * proposal under review; the start-up scenario enters through
 * {@code LoadAlgorithmCatalog}. Scenario names start with their number
 * (S1_…S4_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class BoundariesPartitionsSteps {
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("default");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-12");
   private static final String SUCCESS_STATUS = "200";
   private static final Map<String, Technique> TECHNIQUES = Map.of("valeurs limites", Technique.BOUNDARY_VALUES,
         "partitions d'équivalence", Technique.EQUIVALENCE_PARTITIONS);

   private final InMemoryProposals proposals = new InMemoryProposals();
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);
   private ExampleSet written;
   private RestContract contract;
   private String field;
   private String errorStatus;
   private List<DeclaredAlgorithm> declared;
   private AlgorithmCatalog startedCatalog;
   private DuplicateAlgorithm startRefusal;
   private List<String> switchedOff = List.of();

   // S1_Claire obtient chaque borne du prix et la valeur juste à l'extérieur
   @Given("^une opération qui déclare les réponses (\\d+) et (\\d+) et un champ « ([^»]+) » déclaré entre ([\\d.]+) et ([\\d.]+)$")
   public void aFieldBetween(String success, String error, String fieldName, String minimum, String maximum) {
      prepare(success, error, fieldName, ShopContractMother.numberBetween(minimum, maximum));
   }

   @Given("^l'équipe a désactivé « ([^»]+) » dans sa configuration$")
   public void theTeamSwitchedOff(String algorithm) {
      switchedOff = List.of(algorithm);
   }

   @When("^Claire génère avec la technique « ([^»]+) »$")
   public void claireGeneratesWith(String technique) {
      AlgorithmCatalog catalog = new LoadAlgorithmCatalogHandler(new ClasspathAlgorithmDeclarations())
            .handle(new LoadAlgorithmCatalog());
      GenerateExamplesHandler generateExamples = new GenerateExamplesHandler(
            new RetrieveGenerationSettingsHandler(seededTeamFolder()), document -> contract, (api, examples) -> {
               written = examples;
               return "APIExamples of " + api.displayName();
            }, new SubmitProposalHandler(proposals::save), catalog, new SeededDrawSource());
      Technique selected = TECHNIQUES.get(technique);
      assertNotNull(selected, "technique connue des scénarios : " + technique);
      generateExamples
            .handle(new GenerateExamples(PROPOSAL.value(), TEAM_SPACE, ShopContractMother.DOCUMENT, List.of(selected)));
   }

   @Then("^quatre exemples sont produits pour « ([^»]+) » :$")
   public void fourExamplesAreProduced(String fieldName, DataTable expected) {
      Map<String, String> validityByValue = new LinkedHashMap<>();
      expected.asMaps().forEach(row -> validityByValue.put(row.get("valeur"), row.get("validité")));
      Map<String, String> produced = new LinkedHashMap<>();
      fieldExamples(fieldName).forEach(example -> produced.put(fieldValue(fieldName, example),
            SUCCESS_STATUS.equals(example.response().status()) ? "valide" : "invalide"));
      assertEquals(4, validityByValue.size(), "le scénario énumère quatre exemples");
      assertEquals(validityByValue, produced);
   }

   @Then("^les exemples invalides sont associés à la réponse (\\d+) déclarée$")
   public void invalidExamplesTakeTheDeclaredResponse(String status) {
      List<Example> invalid = fieldExamples(field).stream()
            .filter(example -> !SUCCESS_STATUS.equals(example.response().status())).toList();
      assertFalse(invalid.isEmpty(), "des exemples invalides sont produits");
      invalid.forEach(example -> assertEquals(status, example.response().status(), example.name()));
   }

   @Then("^chacun cite « ([^»]+) »$")
   public void eachCitesTheAlgorithm(String algorithm) {
      ProposalReview review = currentReview();
      assertFalse(review.items().isEmpty(), "la proposition contient des exemples");
      review.items().forEach(
            item -> assertEquals(Optional.of(algorithmRef(algorithm)), item.algorithm(), item.key().toString()));
   }

   // S2_Claire obtient un seul représentant par partition de la taille
   @Given("^une opération qui déclare les réponses (\\d+) et (\\d+) et un champ « ([^»]+) » limité à (\\w+), (\\w+) et (\\w+)$")
   public void aFieldAmong(String success, String error, String fieldName, String first, String second, String third) {
      prepare(success, error, fieldName, ShopContractMother.stringAmong(first, second, third));
   }

   @Then("^un seul exemple valide représente la classe, avec « ([^»]+) »$")
   public void oneValidRepresentative(String value) {
      List<String> valid = fieldExamples(field).stream()
            .filter(example -> SUCCESS_STATUS.equals(example.response().status()))
            .map(example -> fieldValue(field, example)).toList();
      assertEquals(List.of("\"" + value + "\""), valid);
   }

   @Then("^un exemple invalide hors de l'enum, avec « ([^»]+) », est associé à la réponse (\\d+) déclarée$")
   public void oneInvalidValueOnTheDeclaredResponse(String value, String status) {
      List<Example> invalid = fieldExamples(field).stream()
            .filter(example -> !SUCCESS_STATUS.equals(example.response().status())).toList();
      assertEquals(List.of("\"" + value + "\""), invalid.stream().map(example -> fieldValue(field, example)).toList());
      assertEquals(status, invalid.get(0).response().status());
   }

   // S3_Claire voit qu'une quantité sans bornes n'est pas couverte
   @Given("^une opération qui déclare les réponses (\\d+) et (\\d+) et un champ « ([^»]+) » sans minimum ni maximum$")
   public void aFieldWithoutBounds(String success, String error, String fieldName) {
      prepare(success, error, fieldName, ShopContractMother.unboundedInteger());
   }

   @Then("^aucun exemple de borne n'est produit pour « ([^»]+) »$")
   public void noBoundaryExample(String fieldName) {
      assertNotNull(written, "le fichier d'exemples est écrit");
      assertEquals(List.of(), fieldExamples(fieldName));
   }

   @Then("la technique désactivée ne produit aucun exemple")
   public void noExampleAtAll() {
      assertNotNull(written, "le fichier d'exemples est écrit");
      assertTrue(written.isEmpty(), "la technique désactivée ne tourne pas");
   }

   @Then("^le rapport indique « ([^»]+) » comme non couvert par « ([^»]+) »$")
   public void theReportShowsTheFieldUncovered(String fieldName, String algorithm) {
      ProposalReview review = currentReview();
      assertTrue(
            review.uncovered().stream()
                  .anyMatch(gap -> ShopContractMother.OPERATION.equals(gap.operation()) && fieldName.equals(gap.field())
                        && Optional.of(algorithmRef(algorithm)).equals(gap.provenance().algorithm())),
            "non couvert attendu pour " + fieldName + " : " + review.uncovered());
   }

   // S4_Foundry refuse de démarrer avec deux algorithmes identiques
   @Given("^deux algorithmes déclarant « ([^»]+) », depuis « ([^»]+) » et « ([^»]+) »$")
   public void twoAlgorithmsDeclaring(String algorithm, String firstSource, String secondSource) {
      AlgorithmRef ref = algorithmRef(algorithm);
      declared = List.of(new DeclaredAlgorithm(new Declaring(ref), new AlgorithmSource(firstSource)),
            new DeclaredAlgorithm(new Declaring(ref), new AlgorithmSource(secondSource)));
   }

   @When("Foundry démarre")
   public void foundryStarts() {
      try {
         startedCatalog = new LoadAlgorithmCatalogHandler(() -> declared).handle(new LoadAlgorithmCatalog());
      } catch (DuplicateAlgorithm refusal) {
         startRefusal = refusal;
      }
   }

   @Then("le démarrage échoue")
   public void theStartFails() {
      assertNotNull(startRefusal, "le démarrage est refusé");
      assertNull(startedCatalog, "aucun catalogue n'est chargé");
   }

   @Then("^le message nomme « ([^»]+) » et « ([^»]+) »$")
   public void theMessageNamesBothSources(String firstSource, String secondSource) {
      // The message text lives in the message files of foundry-app: the
      // composition root's test asserts it.
      assertNotNull(startRefusal, "le démarrage est refusé");
      assertEquals(Set.of(firstSource, secondSource),
            Set.of(startRefusal.firstSource().name(), startRefusal.secondSource().name()));
   }

   private void prepare(String success, String error, String fieldName, SchemaSpec schema) {
      assertEquals(SUCCESS_STATUS, success, "les scénarios déclarent la réponse de succès 200");
      field = fieldName;
      errorStatus = error;
      contract = ShopContractMother.withField(fieldName, schema, success, errorStatus);
   }

   /** The examples of the selected technique that set the field. */
   private List<Example> fieldExamples(String fieldName) {
      assertNotNull(written, "le fichier d'exemples est écrit");
      return written.stream().filter(example -> example.technique() != Technique.NOMINAL)
            .filter(example -> example.request().body().map(ExampleValue::json)
                  .filter(body -> fieldPattern(fieldName).matcher(body).matches()).isPresent())
            .collect(Collectors.toList());
   }

   private static String fieldValue(String fieldName, Example example) {
      Matcher matcher = fieldPattern(fieldName).matcher(example.request().body().orElseThrow().json());
      assertTrue(matcher.matches(), example.name());
      return matcher.group(1);
   }

   private static Pattern fieldPattern(String fieldName) {
      return Pattern.compile("\\{\"" + Pattern.quote(fieldName) + "\":(.+)\\}");
   }

   private static AlgorithmRef algorithmRef(String text) {
      int separator = text.lastIndexOf(" v");
      return new AlgorithmRef(text.substring(0, separator), Integer.parseInt(text.substring(separator + 2)));
   }

   private ProposalReview currentReview() {
      return retrieveProposal.handle(new RetrieveProposal(PROPOSAL, TEAM_SPACE));
   }

   /** An algorithm that declares a reference and designs nothing. */
   private record Declaring(AlgorithmRef reference) implements DesignAlgorithm {
      @Override
      public List<DesignedValue> values(SchemaSpec field) {
         return List.of();
      }
   }

   /**
    * The team space of these scenarios has a seed (story #32): no outcome of story
    * #12 depends on its value.
    */
   private InMemoryTeamFolder seededTeamFolder() {
      InMemoryTeamFolder folder = new InMemoryTeamFolder();
      folder.configure(TEAM_SPACE, "4211");
      folder.switchOff(TEAM_SPACE, switchedOff.toArray(String[]::new));
      return folder;
   }
}
