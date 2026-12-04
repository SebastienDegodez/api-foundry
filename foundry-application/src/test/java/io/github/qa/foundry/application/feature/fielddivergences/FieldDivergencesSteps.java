package io.github.qa.foundry.application.feature.fielddivergences;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.query.FieldDivergenceList;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ApiDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.DeclaredView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.DivergenceView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.OperationDivergences;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.RuleView;
import io.github.qa.foundry.application.design.query.FieldDivergenceList.ValueView;
import io.github.qa.foundry.application.design.query.ListFieldDivergences;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.fielddivergences.DivergenceTraffic.ServerCall;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of field-divergences.feature: the Collector's exports are kept in
 * the in-memory {@link DivergenceTraffic} as the OTLP reception keeps them; the
 * scenarios enter through Test design's {@code ListFieldDivergences}, wired to
 * the published queries of Traffic observation and Team context as the
 * composition root wires them. Microcks and the bindings are the in-memory
 * {@link CorrectionSources}; the contracts are those {@link OrderContracts}
 * gives the in-memory contract reader. Scenario names start with their number
 * (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class FieldDivergencesSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId SHOP_TEAM = new TeamSpaceId("shop-team");
   private static final Map<String, String> IMPACTS = Map.of("cassant", "breaking", "non cassant", "non-breaking");
   private static final Map<String, String> LEVELS = Map.of("erreur", "error", "avertissement", "warning", "info",
         "info");
   private static final String CUSTOMER = "\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"}";
   private static final String WITHOUT_EMAIL = "\"customer\":{\"id\":\"C-1042\"}";

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final DivergenceTraffic traffic = new DivergenceTraffic();
   private final ApiOwnership ownership = new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources));
   private final RetrieveDeclaredContractFilesHandler declaredFiles = new RetrieveDeclaredContractFilesHandler(sources);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(ownership, sources,
         declaredFiles, new RepositoryDeclaration(sources), sources, sources);
   private final TrafficFlows flows = new TrafficFlows(teamContracts, contractReader, sources,
         new RetrieveTrafficMappingsHandler(teamSpace -> new TrafficMappings(List.of())));
   private final ListFieldDivergencesHandler listDivergences = new ListFieldDivergencesHandler(flows,
         new ListObservedExchangesHandler(traffic, traffic, traffic), new NoPathDecisions());

   private FieldDivergenceList listed;
   private DivergenceView divergence;
   private List<Integer> withoutEmail = List.of();

   @Given("^Order API 1\\.3, importée dans Microcks sans dépôt, donc commune, dont « POST /orders » exige « customer » avec « customer\\.id » et « customer\\.email », borne « total » entre 0 et 100000 et répond 201 avec « status » parmi PENDING et PAID, et dont « GET /orders/\\{orderId\\} » lit une commande$")
   public void orderApi() {
      importApi(OrderContracts.ORDER_API, OrderContracts.orderApi());
   }

   @Given("^le flux « ([^»]+) » rattaché à Order API 1\\.3 par le label foundry-service-name de son APIMetadata$")
   public void aLabel(String service) {
      sources.label(OrderContracts.ORDER_API, "foundry-service-name=" + service.strip());
   }

   @Given("^Shop API 1\\.0, dont « POST /baskets » répond 201, importée dans Microcks depuis le dépôt shop/shop-api que l'administrateur lie à shop-team$")
   public void shopApiOfShopTeam() {
      importApi(OrderContracts.SHOP_API, OrderContracts.shopApi());
      sources.importFrom(OrderContracts.SHOP_API, new RepositoryName(Forge.GITHUB, "shop/shop-api"));
      sources.bind(SHOP_TEAM, new RepositoryScope(Forge.GITHUB, "shop/*"));
   }

   @When("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 37 sans « customer\\.email », chacune dans sa trace$")
   public void fortyCreationsWithoutEmail() {
      withoutEmail = IntStream.rangeClosed(1, 37).boxed().toList();
      export(IntStream.rangeClosed(1, 40)
            .mapToObj(index -> creation(index <= 37 ? WITHOUT_EMAIL : CUSTOMER, 201, "PAID", Map.of())).toList());
   }

   @When("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », dont 12 répondues avec le statut « ([^»]+) »$")
   public void fortyCreationsOfWhichTwelveAnswer(String status) {
      export(IntStream.rangeClosed(1, 40)
            .mapToObj(index -> creation(CUSTOMER, 201, index % 10 < 3 ? status : "PAID", Map.of())).toList());
   }

   @When("^le Collector de payments-team exporte 40 créations de commande de « orders-svc », toutes répondues avec l'en-tête « ([^»]+) »$")
   public void fortyCreationsWithAHeader(String header) {
      export(IntStream.rangeClosed(1, 40)
            .mapToObj(index -> creation(CUSTOMER, 201, "PAID", Map.of(header, "req-" + index))).toList());
   }

   @When("^le Collector de payments-team exporte une création de commande de « orders-svc » sur « /orders\\?dryRun=true », dont « customer\\.id » est le nombre 42 et qui envoie « customer\\.vip », répondue 202$")
   public void aCreationOutsideTheContract() {
      export(List.of(new ServerCall("POST", "/orders", "dryRun=true", 202,
            "{\"customer\":{\"id\":42,\"email\":\"lea.durand@example.com\",\"vip\":true}}", "{\"id\":\"O-1\"}",
            Map.of())));
   }

   @When("^le Collector de payments-team exporte une création de commande de « orders-svc » dont « total » vaut -5, répondue 201$")
   public void aCreationWithANegativeTotal() {
      export(List.of(new ServerCall("POST", "/orders", "", 201, "{" + CUSTOMER + ",\"total\":-5}",
            "{\"id\":\"O-2\",\"status\":\"PAID\"}", Map.of())));
   }

   @When("^le Collector de payments-team exporte 3 créations de panier de « basket-svc » répondues avec l'en-tête « ([^»]+) »$")
   public void threeBaskets(String header) {
      traffic.export(PAYMENTS_TEAM, "basket-svc",
            IntStream.rangeClosed(1, 3)
                  .mapToObj(
                        index -> new ServerCall("POST", "/baskets", "", 201, "{}", "{}", Map.of(header, "B-" + index)))
                  .toList());
   }

   @When("^le Collector de payments-team exporte 3 créations de commande de « orders-svc », répondues avec les statuts « ([^»]+) », « ([^»]+) » et une valeur de 80 caractères$")
   public void threeCreationsWithHiddenStatuses(String masked, String token) {
      export(List.of(creation(CUSTOMER, 201, masked, Map.of()), creation(CUSTOMER, 201, token, Map.of()),
            creation(CUSTOMER, 201, "S".repeat(80), Map.of())));
   }

   @When("^le Collector de payments-team exporte 4 créations de commande de « orders-svc » : un corps JSON tronqué, un « total » qui vaut 1e9999999999, un corps de plus de 1 Mio et une création normale$")
   public void hostileCreations() {
      String answer = "{\"id\":\"O-1\",\"status\":\"PAID\"}";
      export(List.of(
            new ServerCall("POST", "/orders", "", 201, "{\"customer\":{\"id\":\"C-1\",\"email", answer, Map.of()),
            new ServerCall("POST", "/orders", "", 201, "{" + CUSTOMER + ",\"total\":1e9999999999}", answer, Map.of()),
            new ServerCall("POST", "/orders", "", 201, "{" + CUSTOMER + ",\"note\":\"" + "x".repeat(1_100_000) + "\"}",
                  answer, Map.of()),
            creation(CUSTOMER, 201, "PAID", Map.of())));
   }

   @When("^le Collector de payments-team exporte une création de commande de « orders-svc » dont « customer » porte 60 propriétés non déclarées$")
   public void aCreationWithSixtyUndeclaredProperties() {
      String extras = IntStream.rangeClosed(1, 60).mapToObj(index -> "\"extra" + index + "\":" + index)
            .collect(Collectors.joining(","));
      export(List.of(new ServerCall("POST", "/orders", "", 201,
            "{\"customer\":{\"id\":\"C-1042\",\"email\":\"lea.durand@example.com\"," + extras + "}}",
            "{\"id\":\"O-1\",\"status\":\"PAID\"}", Map.of())));
   }

   @When("^Inès ouvre les écarts de payments-team$")
   public void inesOpensTheDivergences() {
      listed = listDivergences.handle(new ListFieldDivergences(PAYMENTS_TEAM));
   }

   @Then("^« ([^»]+) » d'Order API 1\\.3 diverge de façon (cassante|non cassante) sur (\\d+) appels observés$")
   public void theOperationDiverges(String operation, String impact, int calls) {
      OperationDivergences divergences = operation(operation);
      assertEquals(List.of(IMPACTS.get(impact.replace("cassante", "cassant")), calls),
            List.of(divergences.impact(), divergences.calls()));
   }

   @Then("^l'écart « ([^»]+) » est « ([^»]+) », (cassant|non cassant), de niveau (erreur|avertissement|info), dans (\\d+) appels? sur (\\d+)$")
   public void theDivergenceIs(String place, String rule, String impact, String level, int calls, int of) {
      divergence = divergence(place);
      assertEquals(List.of(rule, IMPACTS.get(impact), LEVELS.get(level), calls, of),
            List.of(divergence.rule(), divergence.impact(), divergence.level(), divergence.calls(), divergence.of()));
   }

   @Then("^il cite en preuve les traces des 3 premières créations sans « customer\\.email », et (\\d+) autres$")
   public void itCitesTheFirstThreeTraces(int others) {
      assertEquals(List.of(withoutEmail.subList(0, 3).stream().map(DivergenceTraffic::trace).toList(), others),
            List.of(divergence.evidence(), divergence.unlistedEvidence()));
   }

   @Then("^le contrat y déclare « customer\\.email » obligatoire, de type « ([^»]+) » au format « ([^»]+) »$")
   public void theContractDeclaresTheField(String type, String format) {
      assertEquals(Optional.of(new DeclaredView(true, type, format, List.of())), divergence.declared());
   }

   @Then("^il nomme la valeur « ([^»]+) » dans (\\d+) appels$")
   public void itNamesTheValue(String value, int calls) {
      assertEquals(List.of(List.of(new ValueView(value, calls)), 0, 0),
            List.of(divergence.values(), divergence.otherValues(), divergence.withheldValues()));
   }

   @Then("^le contrat y déclare « status » parmi « ([^»]+) » et « ([^»]+) »$")
   public void theContractDeclaresTheEnumeration(String first, String second) {
      assertEquals(Optional.of(new DeclaredView(false, "string", "", List.of(first, second))), divergence.declared());
   }

   @Then("^les écarts sont classés par « ([^»]+) » selon le catalogue :$")
   public void theCatalogue(String algorithm, DataTable rules) {
      assertEquals(algorithm, listed.algorithm());
      assertEquals(
            rules.asLists().stream().skip(1).map(row -> new RuleView(row.get(0), row.get(1), row.get(2))).toList(),
            listed.rules());
   }

   @Then("^« ([^»]+) » d'Order API 1\\.3 n'apparaît pas dans les écarts$")
   public void theOperationIsNotListed(String operation) {
      assertEquals(List.of(), api(OrderContracts.ORDER_API).stream().flatMap(api -> api.operations().stream())
            .filter(listedOperation -> listedOperation.operation().equals(operation)).toList());
      assertEquals(List.of("POST /orders"), api(OrderContracts.ORDER_API).stream()
            .flatMap(api -> api.operations().stream()).map(OperationDivergences::operation).toList());
   }

   @Then("^les écarts de « POST /orders » d'Order API 1\\.3 sont, dans l'ordre :$")
   public void theDivergencesInOrder(DataTable expected) {
      assertEquals(expected.asLists().stream().skip(1).map(row -> String.join(" | ", row)).toList(),
            operation("POST /orders").divergences().stream().map(view -> String.join(" | ", place(view), view.rule(),
                  view.impact(), view.level(), view.calls() + " / " + view.of())).toList());
   }

   @Then("^aucun écart de Shop API 1\\.0 n'apparaît$")
   public void noShopApi() {
      assertEquals(Optional.empty(), api(OrderContracts.SHOP_API));
      assertTrue(listed.algorithm().startsWith("diff.classifier"), "the list was answered");
   }

   @Then("^les écarts de shop-team sont vides$")
   public void noDivergenceForShopTeam() {
      FieldDivergenceList shop = listDivergences.handle(new ListFieldDivergences(SHOP_TEAM));
      assertEquals(List.of(List.of(), "diff.classifier v1"), List.of(shop.apis(), shop.algorithm()));
   }

   @Then("^il ne nomme aucune valeur et en retient (\\d+)$")
   public void itNamesNoValue(int withheld) {
      assertEquals(List.of(List.of(), 0, withheld),
            List.of(divergence.values(), divergence.otherValues(), divergence.withheldValues()));
   }

   @Then("^« POST /orders » d'Order API 1\\.3 compte (\\d+) appels observés, dont (\\d+) non lus$")
   public void callsAndUnreadCalls(int calls, int unread) {
      OperationDivergences divergences = operation("POST /orders");
      assertEquals(List.of(calls, unread), List.of(divergences.calls(), divergences.unreadCalls()));
   }

   @Then("^« POST /orders » d'Order API 1\\.3 liste (\\d+) écarts « ([^»]+) » et en compte (\\d+) autres$")
   public void listedAndUnlisted(int count, String rule, int unlisted) {
      OperationDivergences divergences = operation("POST /orders");
      assertEquals(List.of(count, Set.of(rule), unlisted),
            List.of(divergences.divergences().size(),
                  divergences.divergences().stream().map(DivergenceView::rule).collect(Collectors.toSet()),
                  divergences.unlisted()));
   }

   private void importApi(ApiIdentity api, RestContract contract) {
      String artifact = api.name().value() + "-" + api.version().value() + ".yaml";
      sources.importApi(api, artifact, "contrat " + api.displayName(),
            new ContractOutline(api, new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of())))));
      contractReader.prepare(artifact, contract);
   }

   private void export(List<ServerCall> calls) {
      traffic.export(PAYMENTS_TEAM, "orders-svc", calls);
   }

   private static ServerCall creation(String customer, int status, String answered, Map<String, String> headers) {
      return new ServerCall("POST", "/orders", "", status, "{" + customer + "}",
            "{\"id\":\"O-1\",\"status\":\"" + answered + "\"}", headers);
   }

   private Optional<ApiDivergences> api(ApiIdentity api) {
      return listed.apis().stream().filter(listedApi -> listedApi.apiName().equals(api.name().value())
            && listedApi.apiVersion().equals(api.version().value())).findFirst();
   }

   private OperationDivergences operation(String operation) {
      return api(OrderContracts.ORDER_API).stream().flatMap(api -> api.operations().stream())
            .filter(listedOperation -> listedOperation.operation().equals(operation)).findFirst()
            .orElseThrow(() -> new AssertionError("no divergence of " + operation + " in " + listed));
   }

   private DivergenceView divergence(String place) {
      List<DivergenceView> found = new ArrayList<>(operation("POST /orders").divergences());
      found.removeIf(view -> !place(view).equals(place));
      assertEquals(1, found.size(), "one divergence at " + place + " in " + listed);
      return found.getFirst();
   }

   /**
    * The place as the screen writes it: « request · customer.email », « 201 ·
    * status », « 201 · header x-request-id », « request · query dryRun », « 202 ».
    */
   private static String place(DivergenceView view) {
      if (view.location().equals("status")) {
         return view.part();
      }
      String field = view.location().equals("body") ? view.field() : view.location() + " " + view.field();
      return view.part() + " · " + field;
   }
}
