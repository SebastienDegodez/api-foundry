package io.github.qa.foundry.application.feature.pipelinegeneration;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.command.GenerateExamples;
import io.github.qa.foundry.application.design.command.GenerateExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.ContractOverview;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.deliverypreview.DeliveryGates;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.proposal.api.CheckDelivery;
import io.github.qa.foundry.application.proposal.api.CheckDeliveryHandler;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.proposal.query.ExportDelivery;
import io.github.qa.foundry.application.proposal.query.ExportDeliveryHandler;
import io.github.qa.foundry.application.proposal.query.OperationCoverageReport;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.Map;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Bindings of pipeline-generation.feature: the use cases a pipeline run chains,
 * in the order of the CLI ({@code foundry generate}): {@code InspectContract},
 * {@code GenerateExamples}, {@code CheckDelivery},
 * {@code ReportOperationCoverage}, {@code ExportDelivery}. The exit code, the
 * printed lines and the real checks are proven by the foundry-cli integration
 * tests, which run the CLI on the reference datasets. Scenario names start with
 * their number (S1_…S3_).
 */
public class PipelineGenerationSteps {
   private static final TeamSpaceId TEAM_SPACE = new TeamSpaceId("payments-team");
   private static final ProposalId PROPOSAL = new ProposalId("proposal-pipeline");
   private static final String EXAMPLES_FILE = "examples/order-api-1.0.examples.yaml";
   /** The checks as the scenarios name them, and their codes. */
   private static final Map<String, String> CHECKS = Map.of("APIExamples valides contre v1alpha1",
         DeliveryCheck.API_EXAMPLES_VALID.code());
   private static final Pattern COVERAGE = Pattern
         .compile("(\\d+)/(\\d+) opérations avec un nominal, (\\d+)/(\\d+) avec une erreur");

   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final DeliveryGate gate = DeliveryGates.gate(DeliveryGates.KEEP_FILES, checks);

   private ApiExamplesWriter writer = (api, examples) -> "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n";
   private DeliveryVerdict verdict;
   private OperationCoverageReport coverage;
   private DeliveryExport export;
   private DeliveryBlocked refusal;

   public PipelineGenerationSteps() {
      teamFolder.configure(TEAM_SPACE, "4211");
      contractReader.prepare(OrderApiContract.document().name(), OrderApiContract.restContract());
   }

   // S1_Karim obtient la génération et le rapport de couverture par opération
   // sans ouvrir l'IHM
   @Given("^le contrat « ([^»]+) » de six opérations dont quatre déclarent une réponse d'erreur, modifié sur la branche principale$")
   public void aContractChangedOnTheMainBranch(String contract) {
      assertEquals(OrderApiContract.NAME, contract);
   }

   @When("le pipeline de Karim lance la génération")
   public void karimsPipelineRunsTheGeneration() {
      ContractOverview overview = new InspectContractHandler(contractReader)
            .handle(new InspectContract(OrderApiContract.document()));
      new GenerateExamplesHandler(new RetrieveGenerationSettingsHandler(teamFolder), contractReader, writer,
            new SubmitProposalHandler(proposals::save), AlgorithmCatalog.of(List.of()), new SeededDrawSource())
            .handle(new GenerateExamples(PROPOSAL.value(), TEAM_SPACE, OrderApiContract.document()));
      verdict = new CheckDeliveryHandler(proposals, gate).handle(new CheckDelivery(PROPOSAL.value(), TEAM_SPACE));
      coverage = new ReportOperationCoverageHandler(proposals)
            .handle(new ReportOperationCoverage(PROPOSAL, TEAM_SPACE, overview.operations()));
      try {
         export = new ExportDeliveryHandler(proposals, gate,
               files -> String.join("\n", files.paths()).getBytes(StandardCharsets.UTF_8))
               .handle(new ExportDelivery(PROPOSAL, TEAM_SPACE));
      } catch (DeliveryBlocked blocked) {
         refusal = blocked;
      }
   }

   @Then("^le rapport de couverture par opération indique « ([^»]+) »$")
   public void theCoverageReportReads(String line) {
      Matcher counts = COVERAGE.matcher(line);
      assertTrue(counts.matches(), line);
      assertNotNull(coverage, "le rapport de couverture est publié");
      assertEquals(Integer.parseInt(counts.group(2)), coverage.operationCount(), "opérations du contrat");
      assertEquals(Integer.parseInt(counts.group(1)), coverage.withNominal(), "opérations avec un nominal");
      assertEquals(Integer.parseInt(counts.group(4)), coverage.operationCount(), "opérations du contrat");
      assertEquals(Integer.parseInt(counts.group(3)), coverage.withError(), "opérations avec une erreur");
      assertEquals(coverage.operationCount(), coverage.operations().size(), "une ligne par opération");
   }

   @Then("^le fichier « ([^»]+) » est produit$")
   public void theFileIsProduced(String path) {
      assertEquals(null, refusal, "aucun contrôle n'est en échec");
      assertNotNull(export, "les fichiers contrôlés sont exportés");
      assertEquals(List.of(path), export.files().stream().map(ProposedFile::path).toList());
      assertEquals(path, new String(export.archive(), StandardCharsets.UTF_8), "l'archive tient le fichier");
   }

   // S2_Le pipeline de Karim échoue en nommant le contrôle quand un fichier
   // APIExamples produit est invalide
   @Given("^une génération de « ([^»]+) » qui produit un fichier APIExamples avec la propriété « ([^»]+) » en trop$")
   public void aGenerationWritingAnUnknownProperty(String contract, String property) {
      assertEquals(OrderApiContract.NAME, contract);
      ApiExamplesWriter valid = writer;
      writer = (api, examples) -> valid.write(api, examples) + property + ": generated\n";
      // The real schema check (ParsedDeliveryChecks) reads the property in the
      // file: proven by the foundry-cli integration tests on this same defect.
      checks.finds(DeliveryCheck.API_EXAMPLES_VALID,
            new CheckFinding(FindingReason.UNKNOWN_PROPERTY, EXAMPLES_FILE, property));
   }

   @Then("^le contrôle en échec « ([^»]+) » est nommé$")
   public void theFailedCheckIsNamed(String check) {
      assertNotNull(verdict, "les contrôles ont tourné");
      assertEquals(false, verdict.deliverable(), "le pipeline signale l'échec");
      assertEquals(List.of(CHECKS.get(check)), verdict.checks().stream()
            .filter(result -> "failed".equals(result.outcome())).map(CheckVerdict::check).toList());
   }

   @Then("aucun fichier n'est produit")
   public void noFileIsProduced() {
      assertNotNull(refusal, "l'export est refusé");
      assertEquals(List.of(DeliveryCheck.API_EXAMPLES_VALID),
            refusal.failed().stream().map(result -> result.check()).toList());
      assertEquals(null, export, "aucun fichier n'est exporté");
   }

   // S3_Le pipeline de Karim réussit sur des artefacts valides malgré une
   // implémentation non conforme
   @Given("^le contrat valide « ([^»]+) » et une implémentation que Microcks juge non conforme$")
   public void aValidContractAndANonConformingImplementation(String contract) {
      assertEquals(OrderApiContract.NAME, contract);
      // No use case of the pipeline takes an implementation or a Microcks test
      // result: there is nothing to give them. The foundry-cli integration test
      // runs a real Microcks conformance test that fails, then the CLI.
   }

   @Then("la génération est livrable")
   public void theGenerationIsDeliverable() {
      assertNotNull(verdict, "les contrôles ont tourné");
      assertTrue(verdict.deliverable(), "aucun contrôle n'est en échec");
   }
}
