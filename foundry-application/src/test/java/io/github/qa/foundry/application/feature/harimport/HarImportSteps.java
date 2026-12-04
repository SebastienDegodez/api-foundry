package io.github.qa.foundry.application.feature.harimport;

import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListServedHosts;
import io.github.qa.foundry.application.design.api.ListServedHostsHandler;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.trafficreception.InMemoryContracts;
import io.github.qa.foundry.application.feature.trafficreception.InMemoryTraffic;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.application.traffic.command.HarCarriesCredentials;
import io.github.qa.foundry.application.traffic.command.HarImportReport;
import io.github.qa.foundry.application.traffic.command.ImportHarFile;
import io.github.qa.foundry.application.traffic.command.ImportHarFileHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.ServedHosts;
import io.github.qa.foundry.application.design.api.ServedHostNames;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamples;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.trafficreception.CandidatesEchoWriter;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.traffic.port.ContractSourcesUnreachable;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import java.util.Optional;
import java.net.URI;
import java.util.List;
import java.util.Map;
import java.util.function.Supplier;

/**
 * Bindings of har-import.feature: the scenarios enter through the command
 * {@code ImportHarFile} of Traffic observation, its port {@code ApiHosts} wired
 * to Test design's {@code ListServedHosts} as the composition root wires it,
 * and read back through {@code ListObservedExchanges} and Test design's
 * {@code TrafficCandidates}, unchanged; every gateway is an in-memory double
 * ({@link InMemoryTraffic}, {@link InMemoryContracts},
 * {@link InMemoryRecordings}, {@link InMemoryContractServers}). The HAR format
 * itself is read by the foundry-infrastructure tests. Scenario names start with
 * their number (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs
 * one scenario.
 */
public class HarImportSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");
   private static final TeamSpaceId BAKERY_TEAM = new TeamSpaceId("bakery-team");
   private static final ApiIdentity API_PASTRY = ApiIdentity.of("API Pastry", "2.0");
   private static final ContractDocument PASTRY_CONTRACT = new ContractDocument("API Pastry-2.0.yaml",
         "contrat API Pastry 2.0 de Microcks");

   private final InMemoryTraffic traffic = new InMemoryTraffic();
   private final InMemoryContracts contracts = new InMemoryContracts();
   private final InMemoryContractServers servers = new InMemoryContractServers();
   private final InMemoryRecordings recordings = new InMemoryRecordings();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(
         new ApiOwnership(contracts, new IdentifyRepositoryOwnerHandler(contracts)), contracts,
         new RetrieveDeclaredContractFilesHandler(contracts), new RepositoryDeclaration(contracts), contracts,
         contracts);
   private final ListServedHostsHandler listServedHosts = new ListServedHostsHandler(teamContracts, servers);
   private final ImportHarFileHandler importHarFile = new ImportHarFileHandler(recordings,
         teamSpace -> servedHosts(listServedHosts.handle(new ListServedHosts(teamSpace))), traffic, traffic, traffic);
   private final ListObservedExchangesHandler listObservedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final TrafficCandidates trafficCandidates = new TrafficCandidates(
         new TrafficFlows(teamContracts, contractReader, contracts,
               new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
         listObservedExchanges, new NoPathDecisions());
   private final ProposeTrafficExamplesHandler proposeTrafficExamples = new ProposeTrafficExamplesHandler(
         trafficCandidates, new CandidatesEchoWriter(),
         new SubmitProposalHandler(new InMemoryProposalRepository()::save),
         new RetrieveGenerationSettingsHandler(new InMemoryTeamFolder()), new SeededDrawSource());

   private RecordedSession session;
   private Supplier<HarImportReport> importing;

   @Given("API Pastry 2.0, avec « GET \\/pastry\\/\\{name} », servie sur « {word} » et importée dans Microcks")
   public void apiPastryServedAndImported(String server) {
      contracts.importApi(API_PASTRY, PASTRY_CONTRACT);
      servers.serve(PASTRY_CONTRACT.name(), URI.create(server).getHost());
      contractReader.prepare(PASTRY_CONTRACT.name(),
            ContractMother.restContract("API Pastry 2.0", List.of(new OperationKey("GET /pastry/{name}"))));
   }

   @Given("API Pastry 2.0 n'est servie sur aucun hôte")
   public void apiPastryServedNowhere() {
      servers.serveNowhere(PASTRY_CONTRACT.name());
   }

   @Given("API Pastry 2.0 est importée dans Microcks depuis le dépôt « {word} », que l'administrateur lie à bakery-team")
   public void apiPastryImportedFromBakery(String repository) {
      contracts.importFrom(API_PASTRY, new RepositoryName(Forge.GITHUB, repository));
      contracts.bind(BAKERY_TEAM, new RepositoryScope(Forge.GITHUB, repository));
   }

   @Given("API Pastry 2.0 déclare la clé d'API « {word} » dans l'URL")
   public void apiPastryDeclaresAQueryKey(String name) {
      servers.declareQueryKey(PASTRY_CONTRACT.name(), name);
   }

   @Given("Microcks ne répond plus à Foundry")
   public void microcksNoLongerAnswers() {
      contracts.stopMicrocks();
   }

   @Given("le HAR « {word} » de {int} requêtes : {int} « GET \\/pastry\\/Millefeuille » vers « {word} », statut {int}, corps de réponse « {} », et {int} « GET \\/assets\\/app.js » vers « {word} »")
   public void theRecordedSession(String file, int requests, int pastryCalls, String pastryHost, int status,
         String body, int assetCalls, String assetHost) {
      session = RecordedSession.of(file, pastryHost, status, body, pastryCalls).withAssets(assetHost, assetCalls);
      assertEquals(requests, session.size());
   }

   @Given("{int} requêtes de « {word} » portent l'en-tête « {word}: {}»")
   public void requestsCarryTheHeader(int requests, String file, String header, String value) {
      session = session.withRequestHeader(requests, header, value.strip());
   }

   @Given("{int} réponse de « {word} » porte l'en-tête « {word}: {}»")
   public void aResponseCarriesTheHeader(int responses, String file, String header, String value) {
      session = session.withResponseHeader(responses, header, value.strip());
   }

   @Given("{int} requêtes de « {word} » visent « {}»")
   public void requestsAimAt(int requests, String file, String target) {
      session = session.withTarget(requests, target.strip());
   }

   @When("Claire importe « {word} » dans l'espace de payments-team")
   public void claireImportsTheFile(String file) {
      importing = () -> importHarFile
            .handle(new ImportHarFile(PAYMENTS_TEAM, recordings.file(file, session.recording())));
   }

   @Then("le rapport d'import compte {int} échanges ajoutés")
   public void theReportCountsTheAddedExchanges(int exchanges) {
      assertEquals(exchanges, importing.get().exchanges());
   }

   @Then("le rapport d'import compte {int} échanges ajoutés et {int} requêtes ignorées")
   public void theReportCountsAddedAndIgnored(int exchanges, int ignored) {
      HarImportReport report = importing.get();
      assertEquals(List.of(exchanges, ignored), List.of(report.exchanges(), report.ignored()));
   }

   @Then("payments-team voit {int} échanges importés « GET {word} », statut {int}, corps de réponse « {} »")
   public void paymentsTeamSeesTheImportedExchanges(int count, String path, int status, String body) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertEquals(count, exchanges.size());
      assertTrue(
            exchanges.stream()
                  .allMatch(exchange -> exchange.method().equals("GET") && exchange.path().equals(path)
                        && exchange.status() == status && exchange.responseBody().orElse("").equals(body)
                        && "application/json".equals(exchange.responseHeaders().get("content-type"))),
            exchanges::toString);
   }

   @Then("claims-team ne voit aucun échange importé")
   public void claimsTeamSeesNoImportedExchange() {
      assertEquals(List.of(), exchangesOf(CLAIMS_TEAM));
   }

   @Then("payments-team ne voit aucun échange importé « GET {word} »")
   public void paymentsTeamSeesNoExchangeOf(String path) {
      importing.get();
      assertTrue(exchangesOf(PAYMENTS_TEAM).stream().noneMatch(exchange -> exchange.path().equals(path)));
   }

   @Then("payments-team ne voit aucun échange importé")
   public void paymentsTeamSeesNoImportedExchange() {
      assertEquals(List.of(), exchangesOf(PAYMENTS_TEAM));
   }

   @Then("l'import est refusé : l'en-tête « {word} » est à masquer")
   public void theImportIsRefused(String header) {
      HarCarriesCredentials refusal = assertThrows(HarCarriesCredentials.class, importing::get);
      assertEquals(List.of(header), refusal.headers());
      assertTrue(!refusal.getMessage().contains("eyJ") && !refusal.getMessage().contains("SESSION="),
            refusal::getMessage);
   }

   @Then("l'import est refusé : le paramètre d'URL « {word} » est à masquer")
   public void theImportIsRefusedForTheQueryParameter(String parameter) {
      HarCarriesCredentials refusal = assertThrows(HarCarriesCredentials.class, importing::get);
      assertEquals(List.of(List.of(), List.of(parameter)), List.of(refusal.headers(), refusal.queryParameters()));
      assertTrue(!refusal.getMessage().contains("9f86d081884c7d65"), refusal::getMessage);
   }

   @Then("l'import est refusé : les contrats de « {word} » n'ont pas pu être lus")
   public void theImportIsRefusedForAnUnreachableSource(String source) {
      ContractSourcesUnreachable refusal = assertThrows(ContractSourcesUnreachable.class, importing::get);
      assertEquals(List.of(source), refusal.sources());
   }

   @Then("aucun échange importé de payments-team ne porte le paramètre d'URL « {word} », les autres paramètres restent")
   public void noImportedExchangeCarriesTheQueryParameter(String parameter) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertEquals(List.of(Optional.of("lang=fr"), Optional.of("lang=fr")),
            exchanges.stream().map(ObservedExchange::query).filter(Optional::isPresent).toList(), exchanges::toString);
      assertTrue(exchanges.stream().noneMatch(exchange -> exchange.query().orElse("").contains(parameter)),
            exchanges::toString);
   }

   @Then("les échanges importés de payments-team gardent la requête « {}»")
   public void theImportedExchangesKeepTheQuery(String query) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertEquals(List.of(Optional.of(query.strip()), Optional.of(query.strip())),
            exchanges.stream().map(ObservedExchange::query).filter(Optional::isPresent).toList(), exchanges::toString);
   }

   @Then("proposer les exemples d'API Pastry 2.0 depuis payments-team est refusé : elle appartient à bakery-team")
   public void proposingIsRefusedOwnedByBakery() {
      ApiOwnedByAnotherTeam refusal = assertThrows(ApiOwnedByAnotherTeam.class, () -> proposeTrafficExamples
            .handle(new ProposeTrafficExamples("traffic-api-pastry", PAYMENTS_TEAM, API_PASTRY)));
      assertEquals(List.of(API_PASTRY, List.of(BAKERY_TEAM)), List.of(refusal.api(), refusal.owner().teams()));
   }

   @Then("aucun échange importé de payments-team ne porte l'en-tête « {word} »")
   public void noImportedExchangeCarriesTheHeader(String header) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertTrue(exchanges.stream().noneMatch(exchange -> exchange.requestHeaders().containsKey(header)
            || exchange.responseHeaders().containsKey(header)), exchanges::toString);
      assertTrue(exchanges.stream().allMatch(exchange -> exchange.requestHeaders().containsKey("accept")),
            "the other headers stay");
   }

   @Then("les candidats de la technique traffic d'API Pastry 2.0 pour « {word} {}» représentent {int} appels")
   public void apiPastryTrafficCandidatesStandFor(String method, String path, int calls) {
      importing.get();
      ApiTrafficCandidates pastry = trafficCandidates.of(PAYMENTS_TEAM).apis().stream()
            .filter(api -> api.api().equals(API_PASTRY)).findFirst().orElseThrow();
      OperationKey operation = new OperationKey(method + " " + path.strip());
      assertEquals(Map.of(operation, calls),
            Map.of(operation,
                  pastry.cases().stream()
                        .filter(found -> found.candidate().operation().equals(operation)
                              && found.candidate().technique().text().equals("traffic"))
                        .mapToInt(found -> found.calls().value()).sum()));
   }

   private static ServedHosts servedHosts(ServedHostNames names) {
      if (!names.unreached().isEmpty()) {
         throw new ContractSourcesUnreachable(names.unreached());
      }
      return ServedHosts.named(names.hosts(), names.queryKeys());
   }

   private List<ObservedExchange> exchangesOf(TeamSpaceId teamSpace) {
      return listObservedExchanges.handle(new ListObservedExchanges(teamSpace));
   }
}
