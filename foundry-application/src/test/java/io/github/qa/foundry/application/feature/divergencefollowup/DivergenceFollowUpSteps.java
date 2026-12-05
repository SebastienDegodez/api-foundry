package io.github.qa.foundry.application.feature.divergencefollowup;

import io.github.qa.foundry.application.teamcontext.AdminBindings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCompatibility;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.contract.api.UpdateContractToTrafficHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.RetrieveContractDeparturesHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.design.command.DecideDivergence;
import io.github.qa.foundry.application.design.command.DecideDivergenceHandler;
import io.github.qa.foundry.application.design.command.DivergenceDecisionsFull;
import io.github.qa.foundry.application.design.query.DivergenceFollowUps;
import io.github.qa.foundry.application.design.query.DivergenceNotFound;
import io.github.qa.foundry.application.design.query.DivergenceReference;
import io.github.qa.foundry.application.design.query.FollowUpView;
import io.github.qa.foundry.application.design.query.ListDivergenceFollowUps;
import io.github.qa.foundry.application.design.query.ListDivergenceFollowUpsHandler;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.application.design.query.MeasureContractCoverageHandler;
import io.github.qa.foundry.application.design.query.MicrocksTestProposal;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.feature.contracttrafficcoverage.NoDictionaries;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import io.github.qa.foundry.domain.contract.CorrectionOutcome;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.application.design.query.ProposeMicrocksTest;
import io.github.qa.foundry.application.design.query.ProposeMicrocksTestHandler;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.fielddivergences.DivergenceTraffic;
import io.github.qa.foundry.application.feature.fielddivergences.DivergenceTraffic.ServerCall;
import io.github.qa.foundry.application.feature.fielddivergences.OrderContracts;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.proposal.port.ContractUpdateWording;
import io.github.qa.foundry.application.proposal.query.ContractCorrectionPreview;
import io.github.qa.foundry.application.proposal.query.PreviewContractUpdate;
import io.github.qa.foundry.application.proposal.query.PreviewContractUpdateHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.contract.AddedOperation;
import io.github.qa.foundry.domain.contract.AddedResponse;
import io.github.qa.foundry.domain.contract.ContractEdit;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.DepartedField;
import io.github.qa.foundry.domain.contract.EnumExtension;
import io.github.qa.foundry.domain.contract.FieldPlace;
import io.github.qa.foundry.domain.contract.FieldTrail;
import io.github.qa.foundry.domain.contract.OperationAddition;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.design.ContractUpdateMode;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.design.DivergenceChoice;
import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.design.DivergenceField;
import io.github.qa.foundry.domain.design.DivergenceKey;
import io.github.qa.foundry.domain.design.DivergenceLocation;
import io.github.qa.foundry.domain.design.DivergenceMode;
import io.github.qa.foundry.domain.design.DivergencePlace;
import io.github.qa.foundry.domain.design.DivergencePoint;
import io.github.qa.foundry.domain.design.DivergenceRule;
import io.github.qa.foundry.domain.design.DivergenceStamp;
import io.github.qa.foundry.domain.design.DivergenceSubject;
import io.github.qa.foundry.domain.design.DivergenceVerdict;
import io.github.qa.foundry.domain.design.FieldPath;
import io.github.qa.foundry.domain.design.RuleTreatment;
import io.github.qa.foundry.domain.contract.TrafficCorrector;
import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.design.PathConfirmation;
import io.github.qa.foundry.domain.design.PathPattern;
import io.github.qa.foundry.domain.design.NamingOrigin;
import io.github.qa.foundry.domain.design.PathDecisionStamp;
import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.application.feature.decisionjournal.InMemoryContractChangeJournal;
import io.github.qa.foundry.application.proposal.command.ContractChangeTrace;
import io.github.qa.foundry.application.proposal.command.OpenContractUpdatePullRequest;
import io.github.qa.foundry.application.proposal.command.OpenContractUpdatePullRequestHandler;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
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
import io.github.qa.foundry.domain.teamcontext.TrafficMapping;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.time.Instant;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.function.Supplier;
import java.util.stream.IntStream;

/**
 * Bindings of divergence-follow-up.feature: the scenarios enter through Test
 * design's {@code DecideDivergence}, {@code ListDivergenceFollowUps} and
 * {@code ProposeMicrocksTest}, and through Proposal and decision's
 * {@code PreviewContractUpdate}, wired as the composition root wires them to
 * the field divergences ({@code ListFieldDivergences}), Contract governance's
 * {@code UpdateContractToTraffic} and the published queries of Traffic
 * observation and Team context. The traffic is the in-memory
 * {@link DivergenceTraffic} of the field divergences; the repository, the
 * administrator's bindings, the YAML editor and the forge are the in-memory
 * {@link CorrectionSources} of the contract correction, the editor answering
 * the revised text a scenario registers and recording the edits it is given;
 * the journal, its clock, the team settings and Microcks are the
 * {@link FollowUpDoubles}. The real YAML patch is proven by the
 * foundry-infrastructure tests, the read of a real Microcks by the foundry-app
 * tests. Scenario names start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class DivergenceFollowUpSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId SHOP_TEAM = new TeamSpaceId("shop-team");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final String FILE = "openapi.yaml";
   private static final ContractLocation LOCATION = ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main",
         FILE);
   private static final String CONTRACT = "the OpenAPI of Order API 1.3";
   private static final String UPDATED = "the OpenAPI of Order API 1.3\nwith what its traffic shows";
   private static final ApiIdentity ORDER_API = OrderContracts.ORDER_API;
   private static final Decider INES = new Decider("ines");
   private static final Decider KARIM = new Decider("karim");
   private static final String CUSTOMER = "\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"}";
   private static final String WITHOUT_EMAIL = "\"customer\":{\"id\":\"C-1042\"}";
   private static final String LONG_STATUS = "SHIPPED-" + "NORTH-".repeat(12);
   private static final Map<String, Boolean> YES_NO = Map.of("oui", true, "non", false);

   private final CorrectionSources sources = new CorrectionSources();
   private final FollowUpDoubles doubles = new FollowUpDoubles();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final DivergenceTraffic traffic = new DivergenceTraffic();
   private final ApiOwnership ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources));
   private final RetrieveDeclaredContractFilesHandler declaredFiles = new RetrieveDeclaredContractFilesHandler(sources);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(ownership, sources,
         declaredFiles, new RepositoryDeclaration(sources), sources, sources);
   private final TrafficFlows flows = new TrafficFlows(teamContracts, contractReader, sources,
         new RetrieveTrafficMappingsHandler(
               teamSpace -> new TrafficMappings(List.of(new TrafficMapping("orders-svc", ORDER_API)))));
   private final ListFieldDivergencesHandler divergences = new ListFieldDivergencesHandler(flows,
         new ListObservedExchangesHandler(traffic, traffic, traffic), new NoPathDecisions());
   private final DecideDivergenceHandler decide = new DecideDivergenceHandler(divergences, doubles, doubles, doubles);
   private final ListDivergenceFollowUpsHandler followUps = new ListDivergenceFollowUpsHandler(divergences, doubles,
         doubles);
   private final ProposeMicrocksTestHandler proposeTest = new ProposeMicrocksTestHandler(divergences, doubles);
   private final MeasureContractCoverageHandler coverage = new MeasureContractCoverageHandler(flows,
         new ListObservedExchangesHandler(traffic, traffic, traffic),
         new PathPatterns(teamContracts, contractReader, new ListObservedExchangesHandler(traffic, traffic, traffic),
               new RetrieveTeamDictionariesHandler(new NoDictionaries()), doubles),
         doubles, new RetrieveObservationWindowHandler(traffic, traffic, traffic), new NoServers());
   private final UpdateContractToTrafficHandler update = new UpdateContractToTrafficHandler(
         new RetrieveContractDeparturesHandler(divergences, doubles, doubles, coverage),
         new RetrieveTeamContractHandler(ownership, sources, declaredFiles, new RepositoryDeclaration(sources),
               sources),
         sources);
   private final PreviewContractUpdateHandler preview = new PreviewContractUpdateHandler(update,
         new ClassifyCompatibilityHandler(sources), AdminBindings.declaredAndBound(sources),
         teamSpace -> Language.ENGLISH, new PlainWording(), new ScriptedDeliveryChecks());
   private OpenedPullRequest openedPullRequest;
   private final InMemoryContractChangeJournal contractChanges = new InMemoryContractChangeJournal();
   private final OpenContractUpdatePullRequestHandler openPullRequest = new OpenContractUpdatePullRequestHandler(update,
         new ClassifyCompatibilityHandler(sources), AdminBindings.declaredAndBound(sources),
         teamSpace -> Language.ENGLISH, new PlainWording(), sources, new ScriptedDeliveryChecks(),
         new ContractChangeTrace(contractChanges, Instant::now));

   private DivergenceFollowUps listed;
   private FollowUpView decided;
   private MicrocksTestProposal proposal;
   private ContractCorrectionPreview previewed;
   private RuntimeException refusal;
   private int journaledBefore;

   @Given("^Order API 1\\.3, dans le dépôt payments/order-api que l'administrateur lie à payments-team, dont « POST /orders » exige « customer » avec « customer\\.id » et « customer\\.email » et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/\\{orderId\\} » lit une commande$")
   public void orderApiInTheRepository() {
      sources.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(ORDER_REPOSITORY, new ContractFilePattern(FILE)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.allow(PAYMENTS_TEAM, ORDER_REPOSITORY);
      sources.commit(LOCATION, CONTRACT,
            new ContractOutline(ORDER_API, new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of())))));
      sources.revise(CONTRACT, UPDATED);
      contractReader.prepare(FILE, OrderContracts.orderApi());
   }

   @Given("^Microcks connaît le service d'Order API 1\\.3 sous l'identifiant « ([^»]+) »$")
   public void microcksKnowsTheService(String identifier) {
      doubles.service(ORDER_API, identifier.strip());
   }

   @Given("^le flux « orders-svc » rattaché à Order API 1\\.3 par une ligne de \\.foundry/mappings\\.yaml$")
   public void theFlowIsMapped() {
      // the mapping orders-svc → Order API 1.3 of every team folder, wired above
   }

   @Given("^payments-team met à jour ses contrats en mode « ([^»]+) »$")
   public void theUpdateMode(String mode) {
      doubles.update(ContractUpdateMode.named(mode.strip()).orElseThrow());
   }

   @Given("^Inès a confirmé le motif « ([^»]+) »$")
   public void inesConfirmedThePattern(String pattern) {
      doubles.record(PAYMENTS_TEAM,
            new PathPatternDecided(new PathConfirmation(PathPattern.parse(pattern.strip(), NamingOrigin.person())),
                  new PathDecisionStamp(INES, Instant.parse("2026-12-04T09:00:00Z"))));
   }

   @Given("^payments-team règle la règle « ([^»]+) » sur « ([^»]+) »$")
   public void aRuleTreatment(String rule, String treatment) {
      doubles.treat(rule(rule), RuleTreatment.named(treatment.strip()).orElseThrow());
   }

   @Given("^payments-team suit ses écarts en mode « ([^»]+) »$")
   public void theTeamMode(String mode) {
      doubles.mode(PAYMENTS_TEAM, DivergenceMode.named(mode.strip()).orElseThrow());
   }

   @Given("^Order API 1\\.3 suit ses écarts en mode « ([^»]+) »$")
   public void theApiMode(String mode) {
      DivergenceMode.named(mode.strip()).ifPresent(own -> doubles.mode(ORDER_API, own));
   }

   @Given("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « ([^»]+) », et 8 lectures de « ([^»]+) »$")
   public void creationsAndHistoryReads(String status, String path) {
      export(PAYMENTS_TEAM,
            IntStream.rangeClosed(1, 40).mapToObj(index -> creation(CUSTOMER, 201, shipped(index, status))).toList());
      export(PAYMENTS_TEAM, IntStream.rangeClosed(1, 8)
            .mapToObj(index -> new ServerCall("GET", path.strip(), "", 200, "", "{\"events\":[]}", Map.of())).toList());
   }

   @Given("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « ([^»]+) », les 28 autres avec « PAID »$")
   public void creationsOfWhichTwelveAnswer(String status) {
      export(PAYMENTS_TEAM,
            IntStream.rangeClosed(1, 40).mapToObj(index -> creation(CUSTOMER, 201, shipped(index, status))).toList());
   }

   @Given("^le Collector de shop-team exporte les mêmes créations de commande de « orders-svc »$")
   public void shopTeamExportsTheSame() {
      export(SHOP_TEAM, IntStream.rangeClosed(1, 40)
            .mapToObj(index -> creation(CUSTOMER, 201, shipped(index, "SHIPPED"))).toList());
   }

   @Given("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\\.email »$")
   public void creationsWithoutEmail() {
      export(PAYMENTS_TEAM, IntStream.rangeClosed(1, 40)
            .mapToObj(index -> creation(index <= 37 ? WITHOUT_EMAIL : CUSTOMER, 201, "PAID")).toList());
   }

   @Given("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\\.email », 12 répondues avec le statut « ([^»]+) », 2 répondues 202, toutes avec l'en-tête « ([^»]+) »$")
   public void fourDivergences(String status, String header) {
      export(PAYMENTS_TEAM,
            IntStream.rangeClosed(1, 40)
                  .mapToObj(index -> new ServerCall("POST", "/orders", "", index > 38 ? 202 : 201,
                        "{" + (index <= 37 ? WITHOUT_EMAIL : CUSTOMER) + "}",
                        "{\"id\":\"O-1\",\"status\":\"" + shipped(index, status) + "\"}",
                        Map.of(header.strip(), "req-" + index)))
                  .toList());
   }

   @Given("^le Collector de payments-team exporte 3 créations de commande de « orders-svc » répondues avec un statut de 80 caractères$")
   public void creationsWithALongStatus() {
      assertEquals(80, LONG_STATUS.length());
      export(PAYMENTS_TEAM,
            IntStream.rangeClosed(1, 3).mapToObj(index -> creation(CUSTOMER, 201, LONG_STATUS)).toList());
   }

   @Given("^le journal de payments-team tient déjà (\\d+) décisions$")
   public void aFullJournal(int count) {
      DivergenceDecided other = new DivergenceDecided(new DivergenceVerdict(
            new DivergenceSubject(ApiIdentity.of("Claims API", "2.0"),
                  new DivergencePoint(new OperationKey("POST /claims"), key("201 · status", "value-outside-enum"))),
            DivergenceChoice.CONTRACT_OUTDATED), new DivergenceStamp(INES, Instant.parse("2026-12-01T09:00:00Z")));
      doubles.fill(PAYMENTS_TEAM,
            IntStream.range(doubles.journal(PAYMENTS_TEAM).size(), count).mapToObj(index -> other).toList());
      journaledBefore = doubles.journal(PAYMENTS_TEAM).size();
   }

   @When("^Inès juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\\.3$")
   public void inesJudgesTheContractOutdated(String place, String operation) {
      decide(PAYMENTS_TEAM, place, operation, "contract-outdated", INES);
      previewed = refused(() -> preview(PAYMENTS_TEAM));
   }

   @When("^Inès juge l'implémentation suspecte sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\\.3$")
   public void inesJudgesTheImplementationSuspect(String place, String operation) {
      decide(PAYMENTS_TEAM, place, operation, "implementation-suspect", INES);
      proposal = refused(() -> proposeTest
            .handle(new ProposeMicrocksTest(PAYMENTS_TEAM, ORDER_API, new OperationKey(operation.strip()))));
   }

   @When("^Inès ignore la règle de l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\\.3$")
   public void inesIgnoresTheRule(String place, String operation) {
      decide(PAYMENTS_TEAM, place, operation, "rule-ignored", INES);
   }

   @When("^Karim, de shop-team, juge le contrat en retard sur l'écart « ([^»]+) » de « ([^»]+) » d'Order API 1\\.3$")
   public void karimJudges(String place, String operation) {
      journaledBefore = doubles.journal(SHOP_TEAM).size() + doubles.journal(PAYMENTS_TEAM).size();
      decide(SHOP_TEAM, place, operation, "contract-outdated", KARIM);
   }

   @When("^Karim, de shop-team, demande le test Microcks de « ([^»]+) » d'Order API 1\\.3$")
   public void karimAsksTheTest(String operation) {
      refused(() -> proposeTest
            .handle(new ProposeMicrocksTest(SHOP_TEAM, ORDER_API, new OperationKey(operation.strip()))));
   }

   @When("^Karim, de shop-team, demande la prévisualisation de la PR d'Order API 1\\.3$")
   public void karimAsksThePreview() {
      refused(() -> preview(SHOP_TEAM));
   }

   @When("^Foundry détecte les écarts de payments-team$")
   public void foundryDetects() {
      listed = followUps.handle(new ListDivergenceFollowUps(PAYMENTS_TEAM));
   }

   @Then("^le journal de payments-team trace « ([^»]+) » sur « ([^»]+) » de « ([^»]+) », décidé par Inès$")
   public void theJournalTraces(String choice, String place, String operation) {
      List<DivergenceDecided> journaled = doubles.journal(PAYMENTS_TEAM);
      assertFalse(journaled.isEmpty(), "the journal traces the decision");
      DivergenceDecided last = journaled.getLast();
      assertEquals(
            new DivergenceSubject(ORDER_API,
                  new DivergencePoint(new OperationKey(operation.strip()), key(place, ruleAt(place).identifier()))),
            last.verdict().subject());
      assertEquals(choice.strip(), last.verdict().choice().identifier());
      assertEquals(INES, last.stamp().decider());
      assertNotNull(decided, "the decision answers the divergence's follow-up");
      assertEquals(List.of(choice.strip(), Optional.of("ines"), Optional.of(last.stamp().decidedAt().toString())),
            List.of(decided.choice(), decided.decider(), decided.decidedAt()));
   }

   @Then("^la prévisualisation de la PR d'Order API 1\\.3 ajoute « ([^»]+) » à l'enum de « ([^»]+) » de « ([^»]+) »$")
   public void thePreviewAddsToTheEnum(String value, String place, String operation) {
      assertTrue(edits().contains(new EnumExtension(departed(operation, place), List.of(value.strip()))),
            "the enumeration gains " + value + ": " + edits());
      FindingCorrectionView correction = correctionAt(operation, "value-outside-enum");
      assertEquals(FindingCorrectionView.CORRECTED, correction.outcome());
      assertEquals("diff.classifier v1", correction.citation());
      assertTrue(previewed.diff().stream().anyMatch(line -> line.text().equals("with what its traffic shows")));
   }

   @Then("^seule l'opération documentée « ([^»]+) » est modifiée : aucune opération n'est ajoutée$")
   public void onlyTheDocumentedOperationChanges(String operation) {
      assertFalse(edits().stream().anyMatch(OperationAddition.class::isInstance), "no operation added: " + edits());
      assertTrue(previewed.corrections().stream().allMatch(correction -> correction.site().equals(operation.strip())));
   }

   @Then("^aucune opération n'est ajoutée : la prévisualisation dit que « ([^»]+) » attend la confirmation de son motif de chemin$")
   public void theOperationAwaitsItsPattern(String operation) {
      assertFalse(edits().stream().anyMatch(OperationAddition.class::isInstance), "no operation added: " + edits());
      FindingCorrectionView awaiting = correctionAt(operation, TrafficCorrector.OPERATION_NOT_DOCUMENTED);
      assertEquals(CorrectionOutcome.PATTERN_NOT_CONFIRMED.identifier(), awaiting.outcome());
      assertEquals(operation.strip(), awaiting.arguments().getFirst());
   }

   @Then("^la PR peut être ouverte sur payments/order-api, branche main$")
   public void thePullRequestCanBeOpened() {
      assertTrue(previewed.deliverable(), "deliverable: " + previewed);
      assertEquals(List.of("github", "payments/order-api", "main"),
            List.of(previewed.target().forge(), previewed.target().repository(), previewed.target().base()));
      OpenedPullRequest opened = openPullRequest.handle(
            new OpenContractUpdatePullRequest(PAYMENTS_TEAM, ORDER_API, previewed.digest(), new Reviewer("ines")));
      assertNotNull(opened, "the pull request is opened when Inès asks for it");
      assertEquals(1, sources.opened().size());
      assertTrue(sources.opened().getFirst().toString().contains("foundry: update"), "titled: " + sources.opened());
      openedPullRequest = opened;
   }

   @Then("^la PR ouverte est tracée au journal des changements de contrat de payments-team, par Inès$")
   public void theOpeningIsJournaled() {
      assertEquals(List.of("update|" + openedPullRequest.address() + "|ines"), contractChanges.deliveries(PAYMENTS_TEAM)
            .stream().map(delivered -> delivered.changed().change().text() + "|"
                  + delivered.delivered().address().value() + "|" + delivered.delivered().stamp().reviewer().name())
            .toList());
   }

   @Then("^elle ajoute l'opération « ([^»]+) », avec le paramètre de chemin « ([^»]+) » et la réponse (\\d{3})$")
   public void itAddsTheOperation(String operation, String parameter, String status) {
      assertTrue(
            edits().contains(new OperationAddition(new OperationKey(operation.strip()),
                  new AddedOperation(List.of(parameter.strip()), new AddedResponse(status, "Observed response")))),
            "the operation is added: " + edits());
      assertEquals(operation.strip(),
            correctionAt(operation, TrafficCorrector.OPERATION_NOT_DOCUMENTED).arguments().getFirst());
   }

   @Then("^Foundry propose de lancer le test Microcks de « ([^»]+) » d'Order API 1\\.3, service « ([^»]+) »$")
   public void foundryProposesTheTest(String operation, String service) {
      assertEquals(
            List.of("Order API", "1.3", operation.strip(), service.strip(),
                  FollowUpDoubles.MICROCKS + "/tests/create?service=" + service.strip()),
            List.of(proposal.apiName(), proposal.apiVersion(), proposal.operation(), proposal.service(),
                  proposal.address()));
      assertFalse(proposal.contractChanged());
   }

   @Then("^le contrat d'Order API 1\\.3 reste inchangé : aucune modification n'est proposée$")
   public void theContractStaysAsItIs() {
      previewed = preview(PAYMENTS_TEAM);
      theContractIsNotChanged();
   }

   @Then("^aucune modification n'est proposée$")
   public void theContractIsNotChanged() {
      assertEquals(0, previewed.corrected());
      assertEquals(List.of(), edits());
      assertEquals(CONTRACT, previewed.revised());
      assertFalse(previewed.deliverable());
   }

   @Then("^la suite des écarts de « ([^»]+) » d'Order API 1\\.3 est :$")
   public void theFollowUps(String operation, DataTable expected) {
      List<List<String>> rows = expected.asMaps().stream().map(
            row -> List.of(row.get("écart"), row.get("règle"), row.get("traitement"), row.get("alerte"), row.get("PR")))
            .toList();
      assertEquals(rows,
            listed.followUps().stream().filter(followUp -> followUp.divergence().operation().equals(operation.strip()))
                  .map(followUp -> List.of(place(followUp.divergence()), followUp.divergence().rule(),
                        followUp.treatment(), followUp.alert() ? "oui" : "non", followUp.pullRequest()))
                  .toList());
   }

   @Then("^payments-team compte (\\d+) alertes?$")
   public void theAlerts(int alerts) {
      listed = followUps.handle(new ListDivergenceFollowUps(PAYMENTS_TEAM));
      assertEquals(alerts, listed.alerts());
      assertEquals(alerts, listed.followUps().stream().filter(FollowUpView::alert).count());
   }

   @Then("^aucune PR n'est ouverte et aucun pipeline n'échoue$")
   public void noPullRequestNoFailure() {
      assertEquals(List.of(), sources.opened());
      assertEquals(List.of(), edits());
      assertTrue(
            listed.followUps().stream()
                  .allMatch(followUp -> followUp.alert() || "none".equals(followUp.pullRequest())
                        || "on-demand".equals(followUp.pullRequest())),
            "a follow-up is an alert or nothing: " + listed.followUps());
      assertEquals("alert-pr-on-demand", listed.mode());
   }

   @Then("^l'écart « ([^»]+) » de « ([^»]+) » donne une alerte « (oui|non) » et une PR « ([^»]+) »$")
   public void theFollowUpOf(String place, String operation, String alert, String pullRequest) {
      listed = followUps.handle(new ListDivergenceFollowUps(PAYMENTS_TEAM));
      FollowUpView followUp = listed.followUps().stream()
            .filter(view -> view.divergence().operation().equals(operation.strip())
                  && place(view.divergence()).equals(place.strip()))
            .findFirst().orElseThrow(() -> new AssertionError("no follow-up of " + place + " in " + listed));
      assertEquals(List.of(YES_NO.get(alert), pullRequest.strip()), List.of(followUp.alert(), followUp.pullRequest()));
   }

   @Then("^la prévisualisation de la PR d'Order API 1\\.3, sans que personne n'ait jugé, corrige (\\d+) écarts?$")
   public void thePreviewWithoutJudgement(int corrected) {
      assertEquals(List.of(), doubles.journal(PAYMENTS_TEAM));
      previewed = preview(PAYMENTS_TEAM);
      assertEquals(corrected, previewed.corrected());
   }

   @Then("^le journal de payments-team tient (\\d+) décisions?$")
   public void theJournalHolds(int count) {
      assertEquals(count, doubles.journal(PAYMENTS_TEAM).size());
      assertNotNull(decided, "a repeated decision still answers the follow-up");
   }

   @Then("^la décision est refusée : « ([^»]+) », rien n'est écrit$")
   public void theDecisionIsRefused(String reason) {
      assertRefused(reason);
      assertEquals(journaledBefore, doubles.journal(SHOP_TEAM).size() + doubles.journal(PAYMENTS_TEAM).size());
   }

   @Then("^la demande est refusée : « ([^»]+) »$")
   public void theRequestIsRefused(String reason) {
      assertRefused(reason);
   }

   @Then("^la prévisualisation de la PR d'Order API 1\\.3 laisse « ([^»]+) » en l'état : « ([^»]+) »$")
   public void thePreviewLeavesIt(String place, String outcome) {
      FindingCorrectionView correction = correctionAt("POST /orders", "value-outside-enum");
      assertEquals(outcome.strip(), correction.outcome());
      assertEquals(place.strip(), correction.arguments().getFirst());
   }

   @Then("^le statut de 80 caractères ne figure ni dans le journal ni dans la prévisualisation$")
   public void theLongStatusIsNowhere() {
      assertFalse(doubles.journal(PAYMENTS_TEAM).toString().contains(LONG_STATUS));
      assertFalse(previewed.toString().contains(LONG_STATUS));
      assertFalse(edits().toString().contains(LONG_STATUS));
   }

   private void decide(TeamSpaceId teamSpaceId, String place, String operation, String choice, Decider decider) {
      refusal = null;
      String[] parts = place.strip().split(" · ", 2);
      String[] field = parts.length > 1 ? parts[1].split(" ", 2) : new String[]{""};
      String location = parts.length == 1 ? "status" : field.length > 1 ? field[0] : "body";
      String name = field.length > 1 ? field[1] : field[0];
      String rule = rule(location, parts[0]).identifier();
      decided = null;
      try {
         decided = decide.handle(new DecideDivergence(teamSpaceId, new DivergenceReference(ORDER_API.name().value(),
               ORDER_API.version().value(), operation.strip(), parts[0], location, name, rule), choice, decider));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   /**
    * The rule a scenario's place speaks of: a status not declared, a header not
    * declared, a required field left out, else a value outside its enumeration.
    */
   private static DivergenceRule rule(String location, String part) {
      if ("status".equals(location)) {
         return DivergenceRule.STATUS_NOT_DECLARED;
      }
      if ("header".equals(location)) {
         return DivergenceRule.HEADER_NOT_DECLARED;
      }
      return "request".equals(part) ? DivergenceRule.REQUIRED_FIELD_ABSENT : DivergenceRule.VALUE_OUTSIDE_ENUM;
   }

   /** The rule a scenario's place speaks of, from its place alone. */
   private static DivergenceRule ruleAt(String place) {
      String[] parts = place.strip().split(" · ", 2);
      String[] field = parts.length > 1 ? parts[1].split(" ", 2) : new String[]{""};
      return rule(parts.length == 1 ? "status" : field.length > 1 ? field[0] : "body", parts[0]);
   }

   private static DivergenceRule rule(String identifier) {
      return Arrays.stream(DivergenceRule.values()).filter(rule -> rule.identifier().equals(identifier.strip()))
            .findFirst().orElseThrow();
   }

   private static DivergenceKey key(String place, String rule) {
      String[] parts = place.strip().split(" · ", 2);
      String[] field = parts.length > 1 ? parts[1].split(" ", 2) : new String[]{""};
      DivergenceLocation location = parts.length == 1
            ? DivergenceLocation.STATUS
            : field.length > 1 ? DivergenceLocation.valueOf(field[0].toUpperCase()) : DivergenceLocation.BODY;
      String names = field.length > 1 ? field[1] : field[0];
      return new DivergenceKey(new DivergencePlace(parts[0], new DivergenceField(location,
            new FieldPath(names.isEmpty() ? List.of() : Arrays.asList(names.split("\\."))))), rule(rule));
   }

   private static DepartedField departed(String operation, String place) {
      String[] parts = place.strip().split(" · ", 2);
      return new DepartedField(new OperationKey(operation.strip()),
            new FieldPlace(parts[0], new FieldTrail("body", Arrays.asList(parts[1].split("\\.")))));
   }

   /** « request · customer.email », « 201 · header x-request-id », « 202 ». */
   private static String place(DivergenceReference divergence) {
      if ("status".equals(divergence.location())) {
         return divergence.part();
      }
      String field = "body".equals(divergence.location())
            ? divergence.field()
            : divergence.location() + " " + divergence.field();
      return divergence.part() + " · " + field;
   }

   private ContractCorrectionPreview preview(TeamSpaceId teamSpaceId) {
      return preview.handle(new PreviewContractUpdate(teamSpaceId, ORDER_API, new Reviewer("ines")));
   }

   private <T> T refused(Supplier<T> asked) {
      try {
         return asked.get();
      } catch (RuntimeException refused) {
         refusal = refused;
         return null;
      }
   }

   private void assertRefused(String reason) {
      assertEquals(reason.strip(), Optional.ofNullable(refusal).map(RuntimeException::getMessage).orElse("none"));
      if ("DivergenceDecisionsFull".equals(reason.strip())) {
         assertEquals(10_000, assertInstanceOf(DivergenceDecisionsFull.class, refusal).limit());
         return;
      }
      assertFalse(assertInstanceOf(DivergenceNotFound.class, refusal).divergence().isBlank());
   }

   private FindingCorrectionView correctionAt(String operation, String rule) {
      return Optional.ofNullable(previewed).stream().flatMap(shown -> shown.corrections().stream())
            .filter(correction -> correction.site().equals(operation.strip()) && correction.rule().equals(rule))
            .findFirst().orElseThrow(() -> new AssertionError("no " + rule + " at " + operation + " in " + previewed));
   }

   private List<ContractEdit> edits() {
      return sources.edits().stream().flatMap(List::stream).toList();
   }

   private void export(TeamSpaceId teamSpaceId, List<ServerCall> calls) {
      traffic.export(teamSpaceId, "orders-svc", calls);
   }

   private static String shipped(int index, String status) {
      return index % 10 >= 1 && index % 10 <= 3 ? status : "PAID";
   }

   private static ServerCall creation(String customer, int status, String answered) {
      return new ServerCall("POST", "/orders", "", status, "{" + customer + "}",
            "{\"id\":\"O-1\",\"status\":\"" + answered + "\"}", Map.of());
   }

   /**
    * The words of the pull request, as the entry point's message files give them.
    */
   private static final class PlainWording implements ContractUpdateWording {
      @Override
      public String title(Language language, String path) {
         return "foundry: update " + path + " to its observed traffic";
      }

      @Override
      public String body(Language language, String author, ContractCorrection correction,
            ContractCompatibility compatibility) {
         return "Asked for by " + author + ": " + correction.corrected() + " changes.";
      }
   }

   /** Contracts that declare no server and no API key. */
   private static final class NoServers implements ContractServers {
      @Override
      public List<String> hostsOf(ContractDocument document) {
         return List.of();
      }

      @Override
      public List<String> queryKeysOf(ContractDocument document) {
         return List.of();
      }
   }
}
