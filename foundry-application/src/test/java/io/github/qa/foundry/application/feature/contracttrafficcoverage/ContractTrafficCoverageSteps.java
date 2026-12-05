package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.query.ContractCoverage;
import io.github.qa.foundry.application.design.query.ContractCoverage.ApiCoverage;
import io.github.qa.foundry.application.design.query.ContractCoverage.OmittedView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedOperationView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UndocumentedParameterView;
import io.github.qa.foundry.application.design.query.ContractCoverage.UnobservedView;
import io.github.qa.foundry.application.design.query.MeasureContractCoverage;
import io.github.qa.foundry.application.design.query.MeasureContractCoverageHandler;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.time.Duration;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of contract-traffic-coverage.feature: the Collector's exports are
 * kept in the in-memory {@link CoverageTraffic} as the OTLP reception keeps
 * them, each at the time it was received; the scenarios enter through Test
 * design's {@code MeasureContractCoverage}, wired to the binding of each flow
 * ({@code TrafficFlows}), the path patterns ({@code PathPatterns}) and Traffic
 * observation's published queries as the composition root wires them. Microcks
 * and the repositories are the in-memory {@link CorrectionSources}; no person
 * decided any path pattern. Scenario names start with their number (S1_, S2_)
 * so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ContractTrafficCoverageSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final Duration NOW = Duration.ZERO;
   private static final String GET = "GET";
   private static final String FILE = "openapi.yaml";

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final CoverageTraffic traffic = new CoverageTraffic();
   private final ListObservedExchangesHandler observedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(
         new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
         new RetrieveDeclaredContractFilesHandler(sources), new RepositoryDeclaration(sources), sources, sources);
   private final NoPathDecisions decisions = new NoPathDecisions();
   private final CoverageServers servers = new CoverageServers();
   private final MeasureContractCoverageHandler coverage = new MeasureContractCoverageHandler(
         new TrafficFlows(teamContracts, contractReader, sources,
               new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
         observedExchanges,
         new PathPatterns(teamContracts, contractReader, observedExchanges,
               new RetrieveTeamDictionariesHandler(new NoDictionaries()), decisions),
         decisions, new RetrieveObservationWindowHandler(traffic, traffic, traffic), servers);

   @Given("^Order API 1\\.3, commune, importée dans Microcks avec « GET /orders » qui déclare le paramètre « status », « GET /orders/\\{orderId\\} » et « DELETE /orders/\\{orderId\\} »$")
   public void orderApiInMicrocks() {
      Map<String, List<String>> operations = new LinkedHashMap<>();
      operations.put("GET /orders", List.of("status"));
      operations.put("GET /orders/{orderId}", List.of("orderId"));
      operations.put("DELETE /orders/{orderId}", List.of("orderId"));
      importApi(ApiIdentity.of("Order API", "1.3"), operations);
   }

   @Given("^Shop API 1\\.0, avec « GET /baskets/\\{basketId\\} », importée dans Microcks depuis le dépôt shop/shop-api, lié par l'administrateur à shop-team$")
   public void shopApiOfShopTeam() {
      ApiIdentity api = ApiIdentity.of("Shop API", "1.0");
      importApi(api, Map.of("GET /baskets/{basketId}", List.of("basketId")));
      sources.importFrom(api, new RepositoryName(Forge.GITHUB, "shop/shop-api"));
      sources.bind(new TeamSpaceId("shop-team"), new RepositoryScope(Forge.GITHUB, "shop/*"));
   }

   @Given("^la copie « openapi\\.yaml » de Order API 1\\.3 dans le dépôt payments/order-api de payments-team, où « GET /orders » déclare aussi le paramètre « size »$")
   public void orderApiInTheRepository() {
      ApiIdentity api = ApiIdentity.of("Order API", "1.3");
      RepositoryName repository = new RepositoryName(Forge.GITHUB, "payments/order-api");
      sources.importFrom(api, repository);
      sources.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(repository, new ContractFilePattern(FILE)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      sources.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      sources.allow(PAYMENTS_TEAM, repository);
      sources.commit(ContractLocation.of(Forge.GITHUB, repository.value(), "main", FILE), "dépôt " + api.displayName(),
            outline(api));
      Map<String, List<String>> operations = new LinkedHashMap<>();
      operations.put("GET /orders", List.of("status", "size"));
      operations.put("GET /orders/{orderId}", List.of("orderId"));
      operations.put("DELETE /orders/{orderId}", List.of("orderId"));
      contractReader.prepare(FILE, CoverageContracts.contract(api, operations));
   }

   @Given("^Order API 1\\.3 qui déclare la clé d'API « ([^»]+) » dans la requête$")
   public void orderApiDeclaresAQueryKey(String name) {
      servers.declareQueryKey("Order API-1.3.yaml", name);
   }

   @Given("^la lecture des clés d'API de Order API 1\\.3 qui échoue$")
   public void theQueryKeysOfOrderApiCannotBeRead() {
      servers.failOn("Order API-1.3.yaml");
   }

   @Given("^Payment API 2\\.1, commune, importée dans Microcks avec « GET /payments »$")
   public void paymentApiInMicrocks() {
      importApi(ApiIdentity.of("Payment API", "2.1"), Map.of("GET /payments", List.of()));
   }

   @Given("^(\\d+) autres API communes importées dans Microcks, chacune avec « GET /items »$")
   public void otherCommonApis(int count) {
      IntStream.rangeClosed(1, count)
            .forEach(index -> importApi(ApiIdentity.of("Item API " + index, "1.0"), Map.of("GET /items", List.of())));
   }

   @Given("^le Collector de payments-team qui a exporté il y a (\\d+) jours (\\d+) appels? « (\\w+) ([^»]+) » du service « ([^»]+) »$")
   public void anOldExport(int days, int count, String method, String path, String service) {
      export(service, count, method, path.strip(), Optional.empty(), Duration.ofDays(days));
   }

   @When("^le Collector de payments-team exporte (\\d+) appels? « (\\w+) ([^»]+) »(?: avec la requête « ([^»]+) »)? du service « ([^»]+) »$")
   public void anExport(int count, String method, String path, String query, String service) {
      export(service, count, method, path.strip(), Optional.ofNullable(query), NOW);
   }

   @When("^le Collector de payments-team exporte 1 appel à chacun des (\\d+) chemins « GET /reports/<mot> » du service « ([^»]+) »$")
   public void manyUndocumentedPaths(int count, String service) {
      traffic.export(PAYMENTS_TEAM, service, IntStream.range(0, count)
            .mapToObj(index -> new CoverageTraffic.Call(GET, "/reports/" + word(index), Optional.empty())).toList(),
            NOW);
   }

   @When("^le Collector de payments-team exporte 1 appel « GET /orders » dont la requête porte (\\d+) noms différents du service « ([^»]+) »$")
   public void manyQueryNames(int count, String service) {
      String query = IntStream.range(0, count).mapToObj(index -> "filter" + word(index) + "=1")
            .collect(Collectors.joining("&"));
      export(service, 1, GET, "/orders", Optional.of(query), NOW);
   }

   @Then("^la couverture de Order API 1\\.3 liste le paramètre « ([^»]+) » de « ([^»]+) », non documenté, dans (\\d+) appels? sur (\\d+)$")
   public void theParameterIsListed(String name, String operation, int calls, int of) {
      assertTrue(orderApi().parameters().contains(new UndocumentedParameterView(operation, name, calls, of)),
            () -> "the undocumented parameters of Order API 1.3 are " + orderApi().parameters());
   }

   @Then("^la couverture de Order API 1\\.3 ne liste aucun autre paramètre$")
   public void noOtherParameter() {
      assertEquals(1, orderApi().parameters().size(),
            () -> "the undocumented parameters of Order API 1.3 are " + orderApi().parameters());
   }

   @Then("^la couverture de Order API 1\\.3 liste l'opération « (\\w+) ([^»]+) », non documentée, appelée (\\d+) fois, avec l'action « proposer l'ajout » et le paramètre de chemin « ([^»]+) »$")
   public void theOperationIsListed(String method, String pattern, int calls, String parameter) {
      assertEquals(List.of(new UndocumentedOperationView(method, pattern, "proposed", List.of(parameter), calls, "200",
            ContractCoverage.PROPOSE_ADDITION)), orderApi().undocumented());
   }

   @Then("^la couverture de Order API 1\\.3 affiche « ([^»]+) » non observée depuis (\\d+) jours, sans alerte$")
   public void theOperationIsNotObserved(String operation, int days) {
      ContractCoverage measured = measure(PAYMENTS_TEAM);
      assertEquals(List.of((long) days, days * 24L), List.of(measured.windowDays(), measured.windowHours()));
      assertTrue(
            api(measured, "Order API", "1.3").unobserved()
                  .contains(new UnobservedView(operation, ContractCoverage.NOT_REPORTED)),
            () -> "the operations not observed are " + api(measured, "Order API", "1.3").unobserved());
   }

   @Then("^la couverture de Order API 1\\.3 n'affiche pas « ([^»]+) » non observée$")
   public void theOperationIsObserved(String operation) {
      ApiCoverage api = orderApi();
      assertFalse(api.unobserved().isEmpty(), "the other operations are listed");
      assertFalse(api.unobserved().stream().map(UnobservedView::operation).toList().contains(operation),
            () -> operation + " is among the operations not observed " + api.unobserved());
   }

   @Then("^la couverture de Order API 1\\.3 n'a observé aucun appel, sur une fenêtre vide, sans alerte$")
   public void noCallOverAnEmptyWindow() {
      ContractCoverage measured = measure(PAYMENTS_TEAM);
      ApiCoverage api = api(measured, "Order API", "1.3");
      assertEquals(List.of(0L, 0L, 0, unobserved("GET /orders", "GET /orders/{orderId}", "DELETE /orders/{orderId}")),
            List.of(measured.windowDays(), measured.windowHours(), api.calls(), api.unobserved()));
   }

   @Then("^la couverture de Order API 1\\.3 n'a observé aucun appel, sans alerte$")
   public void noCall() {
      ApiCoverage api = orderApi();
      assertEquals(List.of(0, unobserved("GET /orders", "GET /orders/{orderId}", "DELETE /orders/{orderId}")),
            List.of(api.calls(), api.unobserved()));
   }

   @Then("^la couverture de Order API 1\\.3 dit qu'elle n'a pas pu être mesurée, sans rien lister d'autre$")
   public void orderApiIsUnmeasured() {
      ApiCoverage api = orderApi();
      assertEquals(
            List.of(0, List.of(), List.of(), List.of(), List.of(new OmittedView(ContractCoverage.UNMEASURED, 1))),
            List.of(api.calls(), api.unobserved(), api.undocumented(), api.parameters(), api.omitted()));
   }

   @Then("^la couverture de Order API 1\\.3 compte (\\d+) appels implicites jamais listés$")
   public void implicitCalls(int count) {
      assertEquals(List.of(new OmittedView("implicit-call", count)), orderApi().omitted());
   }

   @Then("^la couverture de Order API 1\\.3 ne liste aucune opération ni aucun paramètre non documentés$")
   public void nothingUndocumented() {
      ApiCoverage api = orderApi();
      assertEquals(List.of(List.of(), List.of(), List.of()),
            List.of(api.undocumented(), api.parameters(), api.omitted()));
   }

   @Then("^la couverture de Order API 1\\.3 ne liste aucune opération non documentée$")
   public void noUndocumentedOperation() {
      assertEquals(List.of(), orderApi().undocumented());
   }

   @Then("^la couverture de Order API 1\\.3 compte (\\d+) noms de paramètre jamais listés$")
   public void withheldNames(int count) {
      assertEquals(List.of(new OmittedView("withheld-parameter", count)), orderApi().omitted());
   }

   @Then("^la couverture de Order API 1\\.3 liste (\\d+) opérations non documentées et compte (\\d+) appels non listés$")
   public void theUndocumentedOperationsAreBounded(int listed, int unlisted) {
      ApiCoverage api = orderApi();
      assertEquals(List.of(listed, List.of(new OmittedView("undocumented-call", unlisted))),
            List.of(api.undocumented().size(), api.omitted()));
   }

   @Then("^la couverture de Order API 1\\.3 liste (\\d+) paramètres non documentés et compte (\\d+) noms non lus$")
   public void theQueryNamesAreBounded(int listed, int unread) {
      ApiCoverage api = orderApi();
      assertEquals(List.of(listed, List.of(new OmittedView("query-name", unread))),
            List.of(api.parameters().size(), api.omitted()));
   }

   @Then("^la couverture de payments-team mesure (\\d+) contrats et compte (\\d+) contrats non mesurés$")
   public void theCoverageMeasuresAtMost(int measured, int leftOut) {
      ContractCoverage read = measure(PAYMENTS_TEAM);
      assertEquals(List.of(measured, leftOut), List.of(read.apis().size(), read.apisLeftOut()));
   }

   @Then("^la couverture de payments-team mesure Order API 1\\.3 une seule fois, depuis le dépôt$")
   public void orderApiIsMeasuredOnceFromItsRepository() {
      assertEquals(List.of("git"), measure(PAYMENTS_TEAM).apis().stream()
            .filter(api -> api.apiName().equals("Order API")).map(ApiCoverage::source).toList());
   }

   @Then("^la couverture de payments-team ne mesure pas Shop API 1\\.0$")
   public void shopApiIsNotMeasured() {
      ContractCoverage measured = measure(PAYMENTS_TEAM);
      assertEquals(List.of("Order API 1.3"),
            measured.apis().stream().map(api -> api.apiName() + " " + api.apiVersion()).toList());
   }

   @Then("^la couverture de shop-team affiche les 3 opérations de Order API 1\\.3 non observées et ne liste aucune opération non documentée$")
   public void anotherTeamSpaceReadsNoneOfThisTraffic() {
      ApiCoverage api = api(measure(new TeamSpaceId("shop-team")), "Order API", "1.3");
      assertEquals(List.of(unobserved("GET /orders", "GET /orders/{orderId}", "DELETE /orders/{orderId}"), List.of()),
            List.of(api.unobserved(), api.undocumented()));
   }

   private void export(String service, int count, String method, String path, Optional<String> query, Duration ago) {
      traffic.export(PAYMENTS_TEAM, service.strip(), IntStream.range(0, count)
            .mapToObj(index -> new CoverageTraffic.Call(method, path, query.map(String::strip))).toList(), ago);
   }

   private ApiCoverage orderApi() {
      return api(measure(PAYMENTS_TEAM), "Order API", "1.3");
   }

   private ContractCoverage measure(TeamSpaceId teamSpaceId) {
      return coverage.handle(new MeasureContractCoverage(teamSpaceId));
   }

   private static ApiCoverage api(ContractCoverage measured, String name, String version) {
      return measured.apis().stream().filter(api -> api.apiName().equals(name) && api.apiVersion().equals(version))
            .findFirst()
            .orElseThrow(() -> new AssertionError(name + " " + version + " is not among " + measured.apis()));
   }

   private static List<UnobservedView> unobserved(String... operations) {
      return java.util.Arrays.stream(operations)
            .map(operation -> new UnobservedView(operation, ContractCoverage.NOT_REPORTED)).toList();
   }

   /** A word of letters only, never a value: {@code aa}, {@code ab}… */
   private static String word(int index) {
      return "" + (char) ('a' + index / 26) + (char) ('a' + index % 26);
   }

   private void importApi(ApiIdentity api, Map<String, List<String>> operations) {
      String artifact = api.name().value() + "-" + api.version().value() + ".yaml";
      sources.importApi(api, artifact, "contrat " + api.displayName(), outline(api));
      contractReader.prepare(artifact, CoverageContracts.contract(api, operations));
   }

   private static ContractOutline outline(ApiIdentity api) {
      return new ContractOutline(api, new OutlineBody(new OperationOutlines(List.of()),
            new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of()))));
   }
}
