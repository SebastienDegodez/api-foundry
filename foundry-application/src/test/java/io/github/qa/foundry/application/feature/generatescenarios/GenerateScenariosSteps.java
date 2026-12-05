package io.github.qa.foundry.application.feature.generatescenarios;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenarios;
import io.github.qa.foundry.application.design.command.GenerateExamplesFromScenariosHandler;
import io.github.qa.foundry.application.design.query.CheckScenarioFile;
import io.github.qa.foundry.application.design.query.CheckScenarioFileHandler;
import io.github.qa.foundry.application.design.query.ScenarioFileSummary;
import io.github.qa.foundry.application.design.query.ScenarioFileWithoutScenario;
import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioRows;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ScenarioProvenance;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Bindings of generate-scenarios.feature: Lina's team space with an in-memory
 * team folder and no mapping (her scenarios link by their tags), the scenarios
 * of a file read by an in-memory scenario reader (a file that is not Gherkin
 * holds none, as the io.cucumber:gherkin reader answers), each attached file
 * checked through the CheckScenarioFile query, then the generation through
 * GenerateExamplesFromScenarios with the accepted files, read in the proposal
 * review (RetrieveProposal). Scenario names start with their number (S1_, S2_).
 */
public class GenerateScenariosSteps {
   private static final TeamSpaceId LINAS_TEAM = new TeamSpaceId("claims-team");
   private static final String PROPOSAL = "generate-scenarios-1";
   private static final List<String> CLAIMS_OPERATIONS = List.of("lire un sinistre", "déclarer un sinistre",
         "clore un sinistre");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final Map<String, List<Scenario>> scenarios = new HashMap<>();
   private final Map<String, FeatureDocument> files = new HashMap<>();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final ScenarioLinks scenarioLinks = new ScenarioLinks(
         new RetrieveGherkinMappingsHandler(teamSpace -> GherkinMappings.none()),
         feature -> scenarios.getOrDefault(feature.path(), List.of()));
   private final CheckScenarioFileHandler check = new CheckScenarioFileHandler(contractReader, scenarioLinks);
   private final GenerateExamplesFromScenariosHandler generate = new GenerateExamplesFromScenariosHandler(
         new RetrieveGenerationSettingsHandler(teamFolder), contractReader, scenarioLinks,
         (api, examples) -> api.displayName(), new SubmitProposalHandler(proposals::save), new SeededDrawSource());

   private ScenarioFileSummary summary;
   private ProposalReview review;
   private Runnable attaching;

   @Given("^l'équipe de Lina a la graine (\\d+)$")
   public void linasTeamHasTheSeed(String seed) {
      teamFolder.configure(LINAS_TEAM, seed);
   }

   @Given("^Lina a choisi le contrat Claims API 0.9 avec « lire un sinistre », « déclarer un sinistre » et « clore un sinistre »$")
   public void linaChoseTheClaimsContract() {
      contractReader.prepare(ClaimsContracts.DOCUMENT.name(), ClaimsContracts.claims(CLAIMS_OPERATIONS));
   }

   // S1_Lina joint claims.feature
   @Given("^le fichier « ([^»]+) » de Lina avec 3 scénarios, chacun tagué d'une opération du contrat$")
   public void linasFeatureWithThreeTaggedScenarios(String path) {
      List<String> names = List.of("Consulter un sinistre", "Déclarer un sinistre", "Clore un sinistre");
      scenarios.put(path, List.of(0, 1, 2).stream().map(rank -> Scenario.of(path, names.get(rank),
            List.of("@operation:" + ClaimsContracts.operation(CLAIMS_OPERATIONS.get(rank)).value().replace(' ', '_')),
            List.of("Lina " + names.get(rank).toLowerCase()), ScenarioRows.none())).toList());
      files.put(path, new FeatureDocument(path,
            "Feature: Sinistres\n" + String.join("\n", names.stream().map(name -> "  Scenario: " + name).toList())));
   }

   @When("^Lina joint « ([^»]+) » à l'étape 2 puis génère$")
   public void linaAttachesTheFileThenGenerates(String path) {
      summary = attached(path);
      generate.handle(new GenerateExamplesFromScenarios(PROPOSAL, LINAS_TEAM, ClaimsContracts.DOCUMENT,
            List.of(files.get(path))));
      review = new RetrieveProposalHandler(proposals)
            .handle(new RetrieveProposal(new ProposalId(PROPOSAL), LINAS_TEAM));
   }

   @Then("^le fichier est accepté avec (\\d+) scénarios reliés à (\\d+) opérations$")
   public void theFileIsAccepted(int scenarioCount, int operationCount) {
      assertEquals(new ScenarioFileSummary("features/claims.feature", scenarioCount, operationCount), summary);
   }

   @Then("^la proposition contient (\\d+) exemples d'origine « gherkin », chacun citant son scénario de « ([^»]+) »$")
   public void theProposalHoldsTheScenarioExamples(int count, String path) {
      List<ProposalReview.Item> items = review.items().stream().filter(item -> "gherkin".equals(item.technique()))
            .toList();
      assertEquals(count, items.size(), review.items().toString());
      assertEquals(
            List.of(path + "#consulter-un-sinistre", path + "#declarer-un-sinistre", path + "#clore-un-sinistre"),
            items.stream().map(item -> item.scenario().map(ScenarioProvenance::reference).orElse("")).toList());
   }

   // S2_Lina joint un fichier qui n'est pas du Gherkin
   @Given("^le fichier « ([^»]+) » de Lina, qui n'est pas du Gherkin$")
   public void linasFileThatIsNotGherkin(String path) {
      files.put(path, new FeatureDocument(path, "openapi: 3.0.3\ninfo:\n  title: Claims API\n"));
   }

   @When("^Lina joint « ([^»]+) » à l'étape 2$")
   public void linaAttachesTheFile(String path) {
      attaching = () -> attached(path);
   }

   @Then("^le fichier est refusé faute de scénario Gherkin lisible, le refus nommant « ([^»]+) »$")
   public void theFileIsRefused(String path) {
      ScenarioFileWithoutScenario refusal = assertThrows(ScenarioFileWithoutScenario.class, attaching::run);
      assertEquals(path, refusal.path());
   }

   private ScenarioFileSummary attached(String path) {
      return check.handle(new CheckScenarioFile(LINAS_TEAM, ClaimsContracts.DOCUMENT, files.get(path)));
   }
}
