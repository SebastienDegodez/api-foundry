package io.github.qa.foundry.application.feature.contractcompatibility;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.CompatibilityChangeView;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.feature.contractcompatibility.OrderShapes.Variant;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequest;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryContractChangeJournal;
import io.github.qa.foundry.application.proposal.command.ContractChangeTrace;
import io.github.qa.foundry.application.proposal.command.OpenContractCorrectionPullRequestHandler;
import java.time.Instant;
import io.github.qa.foundry.application.proposal.port.ContractCorrectionWording;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrection;
import io.github.qa.foundry.application.proposal.query.PreviewContractCorrectionHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DeclaredResponse;
import io.github.qa.foundry.domain.contract.DeclaredResponses;
import io.github.qa.foundry.domain.contract.Location;
import io.github.qa.foundry.domain.contract.OperationOutline;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.ResponseBody;
import io.github.qa.foundry.domain.contract.Site;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;

/**
 * Bindings of contract-compatibility.feature: the scenarios audit the contracts
 * of payments-team with {@code AuditContracts}, then enter through
 * {@code PreviewContractCorrection} and
 * {@code OpenContractCorrectionPullRequest} of Proposal and decision, wired to
 * Contract governance's {@code CorrectContract} and
 * {@code ClassifyCompatibility} as the composition root wires them; every
 * gateway is the in-memory {@link CorrectionSources}, whose editor answers the
 * version of Order API a scenario says Foundry proposes and whose shape reader
 * answers the shapes of {@link OrderShapes}. Scenario names start with their
 * number (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one
 * scenario.
 */
public class ContractCompatibilitySteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final String FILE = "openapi.yaml";
   private static final ContractLocation LOCATION = ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main",
         FILE);
   private static final Reviewer INES = new Reviewer("ines");
   private static final Map<String, String> COMPATIBILITIES = Map.of("cassant", "breaking", "compatible", "compatible",
         "inchangé", "unchanged");

   private final CorrectionSources sources = new CorrectionSources();
   private final RetrieveDeclaredContractFilesHandler declaredFiles = new RetrieveDeclaredContractFilesHandler(sources);
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(
         new ListTeamContractsHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
               declaredFiles, new RepositoryDeclaration(sources), sources, sources),
         sources, new TeamRulesets(new RetrieveAuditRuleChoicesHandler(teamSpace -> Optional.empty())), sources,
         sources,
         new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               new RetrieveDeclaredContractFilesHandler(sources),
               new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT)));
   private final CorrectContractHandler correctContract = new CorrectContractHandler(
         new RetrieveContractAuditHandler(
               new OwnedAudits(sources, new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
                     new RetrieveDeclaredContractFilesHandler(sources),
                     new RetrievePrimarySourceHandler(teamSpace -> PrimarySource.GIT))),
         new RetrieveTeamContractHandler(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)),
               sources, declaredFiles, new RepositoryDeclaration(sources), sources),
         sources, sources);
   private final ClassifyCompatibilityHandler classify = new ClassifyCompatibilityHandler(sources);
   private final ContractCorrectionWording wording = new CompatibilityWording();
   private final PreviewContractCorrectionHandler preview = new PreviewContractCorrectionHandler(correctContract,
         classify, AdminBindings.declaredAndBound(sources), teamSpace -> Language.ENGLISH, wording,
         new ScriptedDeliveryChecks());
   private final OpenContractCorrectionPullRequestHandler openPullRequest = new OpenContractCorrectionPullRequestHandler(
         correctContract, classify, AdminBindings.declaredAndBound(sources), teamSpace -> Language.ENGLISH, wording,
         sources, new ScriptedDeliveryChecks(),
         new ContractChangeTrace(new InMemoryContractChangeJournal(), Instant::now));

   private String version;
   private String current;
   private ContractCorrectionPreview previewed;

   @Given("Order API 1.3.0 dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, auditée")
   public void orderApi130InTheRepository() {
      inTheRepository("1.3.0");
   }

   @Given("Order API « v1 » dans « openapi.yaml » du dépôt payments\\/order-api de payments-team, auditée")
   public void orderApiV1InTheRepository() {
      inTheRepository("v1");
   }

   @Given("la version que Foundry propose retire PAID de l'enum status")
   public void foundryProposesToRemovePaid() {
      proposes(Variant.PAID_REMOVED);
   }

   @Given("la version que Foundry propose rend customer.email facultatif dans la requête de création de commande")
   public void foundryProposesAnOptionalEmail() {
      proposes(Variant.EMAIL_OPTIONAL);
   }

   @Given("la version que Foundry propose ajoute SHIPPED à l'enum status des réponses")
   public void foundryProposesToAddShipped() {
      proposes(Variant.SHIPPED_ADDED);
   }

   @Given("la version que Foundry propose exige customer.phone dans la requête de création de commande")
   public void foundryProposesARequiredPhone() {
      proposes(Variant.PHONE_REQUIRED);
   }

   @Given("la version que Foundry propose retire l'opération GET \\/orders\\/\\{orderId}")
   public void foundryProposesToRemoveTheReading() {
      proposes(Variant.READ_REMOVED);
   }

   @Given("la version que Foundry propose ne change que la description de la création de commande")
   public void foundryProposesANewDescription() {
      proposes(Variant.DESCRIPTION_CHANGED);
   }

   @When("Inès ouvre la prévisualisation de « {}»")
   public void inesOpensThePreviewOf(String contract) {
      previewed = preview.handle(new PreviewContractCorrection(PAYMENTS_TEAM, contract.strip(), INES));
   }

   @When("Inès ouvre la pull request de la prévisualisation de « {}»")
   public void inesOpensThePullRequestOfThePreviewOf(String contract) {
      inesOpensThePreviewOf(contract);
      openPullRequest.handle(
            new OpenContractCorrectionPullRequest(PAYMENTS_TEAM, previewed.contract(), previewed.digest(), INES));
   }

   @Given("la version que Foundry propose est trop grande pour être comparée")
   public void foundryProposesATooLargeContract() {
      proposes(Variant.PAID_REMOVED);
      sources.unreadable(Variant.PAID_REMOVED.text(version));
   }

   @Then("« diff.classifier v1 » marque le contrat non classé")
   public void theClassifierCouldNotClassify() {
      assertEquals(List.of("diff.classifier v1", "unavailable"),
            List.of(compatibility().algorithm(), compatibility().compatibility()));
   }

   @Then("aucune version n'est suggérée")
   public void noVersionAtAll() {
      assertEquals(List.of("", ""), List.of(compatibility().currentVersion(), compatibility().suggestedVersion()));
   }

   @Then("« diff.classifier v1 » marque le contrat {word}")
   public void theClassifierMarksTheContract(String compatibility) {
      assertEquals(List.of("diff.classifier v1", COMPATIBILITIES.get(compatibility)),
            List.of(compatibility().algorithm(), compatibility().compatibility()));
   }

   @Then("« diff.classifier v1 » marque le contrat risqué pour les clients, en avertissement")
   public void theClassifierMarksTheContractRisky() {
      assertEquals(List.of("diff.classifier v1", "risky"),
            List.of(compatibility().algorithm(), compatibility().compatibility()));
   }

   @Then("les changements sont :")
   public void theChangesAre(DataTable table) {
      assertEquals(
            table.asMaps().stream()
                  .map(row -> List.of(value(row, "opération"), value(row, "partie"), value(row, "emplacement"),
                        value(row, "changement"), value(row, "valeur"), value(row, "verdict")))
                  .toList(),
            compatibility().changes().stream().map(ContractCompatibilitySteps::row).toList());
   }

   @Then("aucun changement n'est listé")
   public void noChangeIsListed() {
      assertEquals(List.of(), compatibility().changes());
   }

   @Then("la version {word} est suggérée à la place de {word}")
   public void theVersionIsSuggested(String suggested, String currentVersion) {
      assertEquals(List.of(currentVersion, suggested),
            List.of(compatibility().currentVersion(), compatibility().suggestedVersion()));
   }

   @Then("aucune version n'est suggérée à la place de « {word} »")
   public void noVersionIsSuggested(String currentVersion) {
      assertEquals(List.of(currentVersion, ""),
            List.of(compatibility().currentVersion(), compatibility().suggestedVersion()));
   }

   @Then("la description de la pull request dit le contrat cassant, par « diff.classifier v1 », avec la version 2.0.0 suggérée")
   public void thePullRequestSaysItBreaks() {
      assertEquals("breaking by diff.classifier v1, 1.3.0 → 2.0.0",
            sources.opened().getFirst().description().body().value());
   }

   private ContractCompatibility compatibility() {
      return previewed.compatibility();
   }

   private void inTheRepository(String written) {
      version = written;
      current = Variant.CURRENT.text(written);
      sources.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(ORDER_REPOSITORY, new ContractFilePattern(FILE)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.allow(PAYMENTS_TEAM, ORDER_REPOSITORY);
      sources.commit(LOCATION, current, outline(written));
      sources.shape(current, Variant.CURRENT.shape(written));
      auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));
   }

   private void proposes(Variant variant) {
      String proposed = variant.text(version);
      sources.revise(current, proposed);
      sources.shape(proposed, variant.shape(version));
   }

   /**
    * What the audit reads of Order API: the creation of an order declares no
    * client error response, so its correction adds one.
    */
   private static ContractOutline outline(String version) {
      Site create = Site.operation(new OperationKey("POST /orders"));
      Site read = Site.operation(new OperationKey("GET /orders/{orderId}"));
      OperationOutlines operations = new OperationOutlines(List.of(
            new OperationOutline(Location.of(create, 8),
                  new DeclaredResponses(List.of(new DeclaredResponse("201", ResponseBody.WITH_EXAMPLE)))),
            new OperationOutline(Location.of(read, 25),
                  new DeclaredResponses(List.of(new DeclaredResponse("200", ResponseBody.WITH_EXAMPLE),
                        new DeclaredResponse("404", ResponseBody.NONE))))));
      return new ContractOutline(ApiIdentity.of("Order API", version), new OutlineBody(operations,
            new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));
   }

   private static String value(Map<String, String> row, String column) {
      return Optional.ofNullable(row.get(column)).orElse("");
   }

   private static List<String> row(CompatibilityChangeView change) {
      return List.of(change.operation(), change.part(), String.join(".", change.location()), change.kind(),
            change.value(), change.verdict());
   }

   /** The words of the pull request: what it says of the compatibility. */
   private static final class CompatibilityWording implements ContractCorrectionWording {
      @Override
      public String title(Language language, String path) {
         return "foundry: correct " + path;
      }

      @Override
      public String body(Language language, String author, ContractCorrection correction,
            ContractCompatibility compatibility) {
         return compatibility.compatibility() + " by " + compatibility.algorithm() + ", "
               + compatibility.currentVersion() + " → " + compatibility.suggestedVersion();
      }
   }
}
