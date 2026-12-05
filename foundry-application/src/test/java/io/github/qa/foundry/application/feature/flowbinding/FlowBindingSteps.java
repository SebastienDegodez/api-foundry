package io.github.qa.foundry.application.feature.flowbinding;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.api.ContractCorrection;
import io.github.qa.foundry.application.contract.api.CorrectContract;
import io.github.qa.foundry.application.contract.api.CorrectContractHandler;
import io.github.qa.foundry.application.contract.api.FindingCorrectionView;
import io.github.qa.foundry.application.contract.command.AuditContracts;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.query.ContractIsSecondarySource;
import io.github.qa.foundry.application.contract.query.ContractSourceList;
import io.github.qa.foundry.application.contract.query.ContractSourceList.ContractSourcesView;
import io.github.qa.foundry.application.contract.query.ContractSourceList.SourceView;
import io.github.qa.foundry.application.contract.query.ListContractAudits;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.contract.query.ListContractSources;
import io.github.qa.foundry.application.contract.query.ListContractSourcesHandler;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.RetrieveTeamContractHandler;
import io.github.qa.foundry.application.design.query.BindTrafficFlows;
import io.github.qa.foundry.application.design.query.BindTrafficFlowsHandler;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.ApiCorrespondenceView;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.BoundFlowView;
import io.github.qa.foundry.application.design.query.TrafficFlowBindings.UnmatchedFlowView;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectedContracts;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractShape;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.Facet;
import io.github.qa.foundry.domain.contract.FacetKind;
import io.github.qa.foundry.domain.contract.FactPlace;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.contract.ShapeFact;
import io.github.qa.foundry.domain.contract.ShapeFacts;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.PrimarySource;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.TrafficMapping;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.IntStream;

/**
 * Bindings of flow-binding.feature: the Collector's exports are kept in the
 * in-memory {@link FlowTraffic} as the OTLP reception keeps them; the scenarios
 * enter through Test design's {@code BindTrafficFlows} and
 * {@code ListTrafficCandidates} (through {@link TrafficCandidates}), Contract
 * governance's {@code AuditContracts}, {@code ListContractAudits},
 * {@code ListContractSources} and {@code CorrectContract}, wired to Team
 * context's published queries as the composition root wires them. Microcks, the
 * repository, the bindings and the audits are the in-memory
 * {@link CorrectionSources}; the team's {@code .foundry/mappings.yaml} and
 * {@code config.yaml} are maps. Scenario names start with their number (S1_,
 * S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class FlowBindingSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final RepositoryName ORDER_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/order-api");
   private static final String FILE = "openapi.yaml";
   private static final ContractLocation LOCATION = ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main",
         FILE);
   private static final OperationKey READ_ORDER = new OperationKey("GET /orders/{orderId}");
   private static final OperationKey CREATE_ORDER = new OperationKey("POST /orders");
   private static final Map<String, String> RULES = Map.of("son service.name", "service-name", "un label Microcks",
         "microcks-label", "une correspondance de l'équipe", "team-mapping");

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final FlowTraffic traffic = new FlowTraffic();
   private final Map<TeamSpaceId, List<TrafficMapping>> mappings = new HashMap<>();
   private final Map<TeamSpaceId, PrimarySource> designations = new HashMap<>();

   private final ApiOwnership ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources));
   private final RetrieveDeclaredContractFilesHandler declaredFiles = new RetrieveDeclaredContractFilesHandler(sources);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(ownership, sources,
         declaredFiles, new RepositoryDeclaration(sources), sources, sources);
   private final RetrievePrimarySourceHandler primarySource = new RetrievePrimarySourceHandler(
         teamSpace -> designations.getOrDefault(teamSpace, PrimarySource.GIT));
   private final TrafficFlows flows = new TrafficFlows(teamContracts, contractReader, sources,
         new RetrieveTrafficMappingsHandler(
               teamSpace -> new TrafficMappings(mappings.getOrDefault(teamSpace, List.of()))));
   private final ListObservedExchangesHandler observedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final BindTrafficFlowsHandler bindTrafficFlows = new BindTrafficFlowsHandler(flows, observedExchanges);
   private final TrafficCandidates trafficCandidates = new TrafficCandidates(flows, observedExchanges,
         new NoPathDecisions());
   private final OwnedAudits ownedAudits = new OwnedAudits(sources, ownership, declaredFiles, primarySource);
   private final AuditContractsHandler auditContracts = new AuditContractsHandler(teamContracts, sources,
         new TeamRulesets(new RetrieveAuditRuleChoicesHandler(teamSpace -> Optional.empty())), sources, sources,
         ownedAudits);
   private final ListContractAuditsHandler listAudits = new ListContractAuditsHandler(ownedAudits);
   private final CorrectContractHandler correctContract = new CorrectContractHandler(
         new RetrieveContractAuditHandler(ownedAudits), new RetrieveTeamContractHandler(ownership, sources,
               declaredFiles, new RepositoryDeclaration(sources), sources),
         sources, sources);
   private final ListContractSourcesHandler listSources = new ListContractSourcesHandler(teamContracts, sources,
         primarySource, new ClassifyCompatibilityHandler(sources));

   private RuntimeException refusal;
   private ContractSourceList listed;

   @Given("^API Pastry 2\\.0, avec « GET /pastry/\\{name\\} », et Order API 1\\.3, avec « GET /orders/\\{id\\} », importées dans Microcks sans dépôt, donc communes$")
   public void twoCommonApis() {
      importCommon("API Pastry", "2.0", "GET /pastry/{name}");
      importCommon("Order API", "1.3", "GET /orders/{id}");
   }

   @Given("^(.+) (\\d+\\.\\d+), avec « (GET [^»]+) », importée dans Microcks sans dépôt$")
   public void aCommonApi(String name, String version, String operation) {
      importCommon(name, version, operation);
   }

   @Given("^(.+) (\\d+\\.\\d+), avec « (GET [^»]+) », importée dans Microcks depuis le dépôt ([^ ]+) que l'administrateur lie à ([^ ]+)$")
   public void anApiOfAnotherTeam(String name, String version, String operation, String repository, String team) {
      ApiIdentity api = importCommon(name, version, operation);
      sources.importFrom(api, new RepositoryName(Forge.GITHUB, repository));
      sources.bind(new TeamSpaceId(team),
            new RepositoryScope(Forge.GITHUB, repository.substring(0, repository.indexOf('/')) + "/*"));
   }

   @Given("^le label « foundry-service-name=([^»]+) » posé sur (.+) (\\d+\\.\\d+) par son APIMetadata dans Microcks$")
   public void aLabel(String service, String name, String version) {
      sources.label(ApiIdentity.of(name, version), "foundry-service-name=" + service.strip());
   }

   @Given("^le fichier \\.foundry/mappings\\.yaml de payments-team qui rattache « ([^»]+) » à (.+) (\\d+\\.\\d+)$")
   public void aMappingLine(String service, String name, String version) {
      mappings.computeIfAbsent(PAYMENTS_TEAM, none -> new ArrayList<>())
            .add(new TrafficMapping(service.strip(), ApiIdentity.of(name, version)));
   }

   @Given("^Order API 1\\.3, avec la référence mal orthographiée, importée dans Microcks et dans « openapi\\.yaml » du dépôt payments/order-api de payments-team$")
   public void orderApiInBothSources() {
      String content = CorrectedContracts.withBothDefects();
      ContractOutline outline = CorrectedContracts.outline(0, CorrectedContracts.ADRESS, false);
      sources.importApi(CorrectedContracts.ORDER_API, "Order API-1.3.yaml", content, outline);
      sources.importFrom(CorrectedContracts.ORDER_API, ORDER_REPOSITORY);
      sources.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(ORDER_REPOSITORY, new ContractFilePattern(FILE)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.allow(PAYMENTS_TEAM, ORDER_REPOSITORY);
      sources.commit(LOCATION, content, outline);
      sources.revise(content, CorrectedContracts.corrected());
      contractReader.prepare("Order API-1.3.yaml",
            ContractMother.restContract("Order API 1.3", List.of(new OperationKey("GET /orders/{id}"))));
      contractReader.prepare(FILE,
            ContractMother.restContract("Order API 1.3", List.of(new OperationKey("GET /orders/{id}"))));
      sources.shape(content, shape(List.of(CREATE_ORDER, READ_ORDER)));
   }

   @Given("^la copie « openapi\\.yaml » du dépôt qui ne déclare plus « GET /orders/\\{orderId\\} »$")
   public void theRepositoryCopyNoLongerDeclaresTheRead() {
      String content = CorrectedContracts.withBothDefects() + "# GET /orders/{orderId} removed\n";
      sources.commit(LOCATION, content, CorrectedContracts.outline(0, CorrectedContracts.ADRESS, false));
      sources.shape(content, shape(List.of(CREATE_ORDER)));
   }

   @Given("^une seconde copie « openapi-copy\\.yaml » de la même version dans le dépôt$")
   public void aSecondRepositoryCopyOfTheSameVersion() {
      String content = CorrectedContracts.withBothDefects() + "# second copy\n";
      sources.setUp(PAYMENTS_TEAM,
            new TeamSetup(new ContractSource(ORDER_REPOSITORY, new ContractFilePattern("{openapi,openapi-copy}.yaml")),
                  new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.commit(ContractLocation.of(Forge.GITHUB, ORDER_REPOSITORY.value(), "main", "openapi-copy.yaml"), content,
            CorrectedContracts.outline(0, CorrectedContracts.ADRESS, false));
      sources.revise(content, CorrectedContracts.corrected());
      sources.shape(content, shape(List.of(CREATE_ORDER, READ_ORDER)));
      contractReader.prepare("openapi-copy.yaml",
            ContractMother.restContract("Order API 1.3", List.of(new OperationKey("GET /orders/{id}"))));
   }

   @Then("^(.+) (\\d+\\.\\d+) a pour source primaire « ([^»]+) » et pour sources secondaires « ([^»]+) » et « ([^»]+) »$")
   public void theApiHasTwoSecondaries(String name, String version, String primary, String first, String second) {
      assertEquals(List.of(List.of(primary.strip(), first.strip()), List.of(primary.strip(), second.strip())),
            listed.apis().stream().filter(api -> api.apiName().equals(name.strip()) && api.apiVersion().equals(version))
                  .map(api -> List.of(api.primary().key(), api.secondary().map(SourceView::key).orElse(""))).toList());
   }

   @Given("^le fichier \\.foundry/mappings\\.yaml de payments-team qui rattache chacun des services « svc-1 » à « svc-(\\d+) » à (.+) (\\d+\\.\\d+)$")
   public void manyMappingLines(int last, String name, String version) {
      IntStream.rangeClosed(1, last).forEach(index -> aMappingLine("svc-" + index, name, version));
   }

   @Given("^la copie « openapi\\.yaml » du dépôt passée à (.+) (\\d+\\.\\d+)$")
   public void theRepositoryCopyMovesToAnotherVersion(String name, String version) {
      String content = CorrectedContracts.withBothDefects() + "# " + name + " " + version + "\n";
      ContractOutline outline = CorrectedContracts.outline(0, CorrectedContracts.ADRESS, false);
      sources.commit(LOCATION, content, new ContractOutline(ApiIdentity.of(name.strip(), version), outline.body()));
      sources.revise(content, CorrectedContracts.corrected());
      sources.shape(content, shape(List.of(CREATE_ORDER, READ_ORDER)));
   }

   @Given("^Microcks qui ne répond plus aux lectures des flux$")
   public void microcksStopsAnswering() {
      sources.stopMicrocks();
   }

   @Then("^le trafic non rattaché de payments-team ne dit d'aucune ligne qu'elle nomme une API inconnue$")
   public void noUnmatchedFlowNamesAnUnknownApi() {
      assertEquals(List.of(),
            bindings().unmatched().stream().map(UnmatchedFlowView::unknownApi).flatMap(Optional::stream).toList());
   }

   @Given("^la configuration de payments-team qui désigne Microcks source primaire$")
   public void microcksIsDesignatedPrimary() {
      designations.put(PAYMENTS_TEAM, PrimarySource.MICROCKS);
   }

   @Given("^l'audit des contrats de payments-team qu'Inès lance$")
   public void inesAuditsTheContracts() {
      auditContracts.handle(new AuditContracts(PAYMENTS_TEAM));
   }

   @When("^le Collector de payments-team exporte (\\d+) lectures? « GET ([^»]+) » du service « ([^»]+) »(?: sur l'hôte « ([^»]+) »)?$")
   public void theCollectorExports(int reads, String path, String service, String host) {
      traffic.export(PAYMENTS_TEAM, reads, path.strip(), service.strip(), Optional.ofNullable(host).map(String::strip));
   }

   @When("^le Collector de payments-team exporte 1 lecture « GET ([^»]+) » de chacun des services « svc-1 » à « svc-(\\d+) »$")
   public void theCollectorExportsManyServices(String path, int last) {
      IntStream.rangeClosed(1, last)
            .forEach(index -> traffic.export(PAYMENTS_TEAM, 1, path.strip(), "svc-" + index, Optional.empty()));
   }

   @When("^Inès demande la correction de la copie « ([^»]+) »$")
   public void inesAsksForTheCorrectionOfTheCopy(String contract) {
      try {
         correctContract.handle(new CorrectContract(PAYMENTS_TEAM, contract.strip()));
      } catch (RuntimeException refused) {
         refusal = refused;
      }
   }

   @When("^Inès liste les sources des contrats de payments-team$")
   public void inesListsTheSources() {
      listed = listSources.handle(new ListContractSources(PAYMENTS_TEAM));
   }

   @Then("^le flux « ([^»]+) » est rattaché à (.+) (\\d+\\.\\d+) par (son service\\.name|un label Microcks|une correspondance de l'équipe), avec (\\d+) échanges$")
   public void theFlowIsBound(String service, String name, String version, String rule, int exchanges) {
      assertEquals(List.of(new BoundFlowView(service.strip(), RULES.get(rule), exchanges)),
            api(bindings(), name, version).flows());
   }

   @Then("^le trafic non rattaché de payments-team est vide$")
   public void noUnmatchedTraffic() {
      TrafficFlowBindings bindings = bindings();
      assertEquals(List.of(0), List.of(bindings.unmatched().size() + bindings.unlisted()));
   }

   @Then("^les candidats du trafic de payments-team ne concernent que (.+) (\\d+\\.\\d+), avec (\\d+) candidats?$")
   public void theCandidatesConcernOnly(String name, String version, int candidates) {
      assertEquals(List.of(ApiIdentity.of(name, version) + " " + candidates), trafficCandidates.of(PAYMENTS_TEAM).apis()
            .stream().map(api -> api.api() + " " + api.examples().stream().count()).toList());
   }

   @Then("^(.+) (\\d+\\.\\d+) annonce les correspondances « ([^»]+) » et « ([^»]+) »$")
   public void theApiAnnouncesItsCorrespondences(String name, String version, String first, String second) {
      assertEquals(List.of(first.strip(), second.strip()), api(bindings(), name, version).correspondences().stream()
            .map(correspondence -> correspondence.rule() + ":" + correspondence.name()).toList());
   }

   @Then("^la correction est refusée : « ([^»]+) » est une source secondaire, sa source primaire est « ([^»]+) »$")
   public void theCorrectionIsRefused(String contract, String primary) {
      ContractIsSecondarySource secondary = assertInstanceOf(ContractIsSecondarySource.class, refusal);
      assertEquals(List.of(contract.strip(), primary.strip()), List.of(secondary.contract(), secondary.primary()));
      refusal = null;
   }

   @Then("^la correction de « ([^»]+) » corrige la référence mal orthographiée$")
   public void theCorrectionOfThePrimaryCorrectsTheReference(String contract) {
      ContractCorrection correction = correctContract.handle(new CorrectContract(PAYMENTS_TEAM, contract.strip()));
      FindingCorrectionView reference = correction.corrections().stream()
            .filter(view -> view.citation().equals("audit.references v1")).findFirst().orElseThrow();
      assertEquals(List.of(FindingCorrectionView.CORRECTED, CorrectedContracts.ADDRESS),
            List.of(reference.outcome(), reference.correction()));
   }

   @Then("^l'audit montre « ([^»]+) » secondaire et « ([^»]+) » primaire$")
   public void theAuditShowsTheRoles(String secondary, String primary) {
      Map<String, String> roles = new HashMap<>();
      listAudits.handle(new ListContractAudits(PAYMENTS_TEAM)).contracts()
            .forEach(summary -> roles.put(summary.key(), summary.role()));
      assertEquals(List.of("secondary", "primary"), List.of(roles.get(secondary.strip()), roles.get(primary.strip())));
   }

   @Then("^(.+) (\\d+\\.\\d+) a pour source primaire « ([^»]+) » et pour source secondaire « ([^»]+) », qui en diffère sur (\\d+) opérations?$")
   public void theSecondaryDiffers(String name, String version, String primary, String secondary, int operations) {
      assertEquals(List.of(primary.strip(), secondary.strip(), ContractSourceList.DIFFERS, operations),
            sourcesOf(name, version));
   }

   @Then("^(.+) (\\d+\\.\\d+) a pour seule source « ([^»]+) »$")
   public void theApiHasOneSource(String name, String version, String primary) {
      assertEquals(List.of(primary.strip(), "", ContractSourceList.NOT_COMPARED, 0), sourcesOf(name, version));
   }

   @Then("^l'audit montre « ([^»]+) » sans copie dans Microcks et « ([^»]+) » primaire$")
   public void theAuditShowsARepositoryCopyAlone(String alone, String primary) {
      Map<String, String> roles = new HashMap<>();
      listAudits.handle(new ListContractAudits(PAYMENTS_TEAM)).contracts()
            .forEach(summary -> roles.put(summary.key(), summary.role()));
      assertEquals(List.of("no-microcks-copy", "primary"),
            List.of(roles.get(alone.strip()), roles.get(primary.strip())));
   }

   @Then("^(.+) (\\d+\\.\\d+) a pour source primaire « ([^»]+) » et pour source secondaire « ([^»]+) », identique$")
   public void theSecondaryIsInSync(String name, String version, String primary, String secondary) {
      assertEquals(List.of(primary.strip(), secondary.strip(), ContractSourceList.IN_SYNC, 0),
            sourcesOf(name, version));
   }

   @Then("^le trafic non rattaché de payments-team liste « ([^»]+) » sur l'hôte « ([^»]+) », avec (\\d+) échanges$")
   public void theUnmatchedTrafficListsTheFlow(String service, String host, int exchanges) {
      assertEquals(
            List.of(new UnmatchedFlowView(service.strip(), Optional.of(host.strip()), exchanges, Optional.empty())),
            bindings().unmatched());
   }

   @Then("^aucun flux n'est rattaché$")
   public void noFlowIsBound() {
      assertEquals(List.of(),
            bindings().apis().stream().flatMap(api -> api.flows().stream()).map(BoundFlowView::service).toList());
   }

   @Then("^le trafic non rattaché de payments-team liste « ([^»]+) » et « ([^»]+) »$")
   public void theUnmatchedTrafficListsBoth(String first, String second) {
      assertEquals(List.of(first.strip(), second.strip()),
            bindings().unmatched().stream().map(UnmatchedFlowView::service).toList());
   }

   @Then("^(.+) (\\d+\\.\\d+) n'est pas parmi les contrats que payments-team voit rattachés$")
   public void theApiIsNotAmongTheBoundContracts(String name, String version) {
      TrafficFlowBindings bindings = bindings();
      assertFalse(bindings.apis().isEmpty(), "the team's own and common contracts are listed");
      assertFalse(bindings.apis().stream().map(api -> api.apiName() + " " + api.apiVersion()).toList()
            .contains(name + " " + version));
   }

   @Then("^le trafic non rattaché de payments-team liste (\\d+) flux, de « ([^»]+) » à « ([^»]+) », et en compte (\\d+) de plus$")
   public void theUnmatchedTrafficIsBounded(int count, String first, String last, int more) {
      TrafficFlowBindings bindings = bindings();
      List<String> services = bindings.unmatched().stream().map(UnmatchedFlowView::service).toList();
      assertEquals(List.of(count, first.strip(), last.strip(), more),
            List.of(services.size(), services.isEmpty() ? "" : services.getFirst(),
                  services.isEmpty() ? "" : services.getLast(), bindings.unlisted()));
   }

   @Then("^le trafic non rattaché de payments-team dit que la ligne de « ([^»]+) » nomme (.+), une API inconnue$")
   public void theUnmatchedFlowNamesAnUnknownApi(String service, String api) {
      assertEquals(List.of(Optional.of(api.strip())), bindings().unmatched().stream()
            .filter(flow -> flow.service().equals(service.strip())).map(UnmatchedFlowView::unknownApi).toList());
   }

   @Then("^(.+) (\\d+\\.\\d+) liste (\\d+) flux rattachés, de « ([^»]+) » à « ([^»]+) », et en compte (\\d+) de plus$")
   public void theBoundFlowsAreBounded(String name, String version, int count, String first, String last, int more) {
      ApiCorrespondenceView api = api(bindings(), name, version);
      List<String> services = api.flows().stream().map(BoundFlowView::service).toList();
      assertEquals(List.of(count, first.strip(), last.strip(), more),
            List.of(services.size(), services.isEmpty() ? "" : services.getFirst(),
                  services.isEmpty() ? "" : services.getLast(), api.unlisted()));
   }

   private TrafficFlowBindings bindings() {
      return bindTrafficFlows.handle(new BindTrafficFlows(PAYMENTS_TEAM));
   }

   private static ApiCorrespondenceView api(TrafficFlowBindings bindings, String name, String version) {
      return bindings.apis().stream()
            .filter(api -> api.apiName().equals(name.strip()) && api.apiVersion().equals(version)).findFirst()
            .orElseThrow(() -> new AssertionError(name + " " + version + " is not among " + bindings.apis()));
   }

   private List<Object> sourcesOf(String name, String version) {
      ContractSourcesView view = listed.apis().stream()
            .filter(api -> api.apiName().equals(name.strip()) && api.apiVersion().equals(version)).findFirst()
            .orElseThrow(() -> new AssertionError(name + " " + version + " is not among " + listed.apis()));
      return List.of(view.primary().key(), view.secondary().map(SourceView::key).orElse(""), view.comparison(),
            view.operations());
   }

   private ApiIdentity importCommon(String name, String version, String operation) {
      ApiIdentity api = ApiIdentity.of(name.strip(), version);
      String artifact = api.name().value() + "-" + version + ".yaml";
      sources.importApi(api, artifact, "contrat " + api.displayName(),
            new ContractOutline(api, new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of())))));
      contractReader.prepare(artifact,
            ContractMother.restContract(api.displayName(), List.of(new OperationKey(operation.strip()))));
      return api;
   }

   private static ContractShape shape(List<OperationKey> operations) {
      return new ContractShape(new ContractVersion("1.3.0"), new ShapeFacts(operations.stream()
            .map(operation -> new ShapeFact(FactPlace.of(operation), Facet.of(FacetKind.OPERATION))).toList()));
   }
}
