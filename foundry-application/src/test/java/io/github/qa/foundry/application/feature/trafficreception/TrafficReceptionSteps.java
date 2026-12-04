package io.github.qa.foundry.application.feature.trafficreception;

import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.shared.ApiOwner;
import io.github.qa.foundry.domain.shared.ApiOwnedByAnotherTeam;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamples;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.design.command.TrafficCandidatesNotFound;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.ListTrafficCandidates;
import io.github.qa.foundry.application.design.query.ListTrafficCandidatesHandler;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.application.traffic.command.ForgetExpiredTraffic;
import io.github.qa.foundry.application.traffic.command.ForgetExpiredTrafficHandler;
import io.github.qa.foundry.application.traffic.command.IngestTraces;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTraces;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTracesHandler;
import io.github.qa.foundry.application.traffic.command.ReceptionReport;
import io.github.qa.foundry.application.traffic.command.TrafficTokenRefused;
import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReception;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReceptionHandler;
import io.github.qa.foundry.application.traffic.query.TrafficReceptionSummary;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.RetentionPeriod;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import java.time.Duration;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Bindings of traffic-reception.feature: the scenarios enter through the
 * command {@code IngestTraces} and the queries {@code ListObservedExchanges}
 * and {@code SummarizeTrafficReception} of Traffic observation, and through
 * Test design's {@code ListTrafficCandidates} and
 * {@code ProposeTrafficExamples}, wired to {@code ListTeamContracts} and the
 * proposal's open host service as the composition root wires them; every
 * gateway is an in-memory double ({@link InMemoryTraffic},
 * {@link InMemoryContracts}). Scenario names start with their number (S1_, S2_)
 * so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class TrafficReceptionSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");
   private static final TeamSpaceId BAKERY_TEAM = new TeamSpaceId("bakery-team");
   private static final RepositoryName PASTRY_REPOSITORY = new RepositoryName(Forge.GITHUB, "payments/api-pastry");
   private static final ApiIdentity API_PASTRY = ApiIdentity.of("API Pastry", "2.0");
   private static final String RESPONSE_BODY = "http.response.body.content";
   private static final String MILLEFEUILLE = "GET /pastry/Millefeuille";

   private final InMemoryTraffic traffic = new InMemoryTraffic();
   private final InMemoryContracts contracts = new InMemoryContracts();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final ForgetExpiredTrafficHandler forgetExpiredTraffic = new ForgetExpiredTrafficHandler(traffic, traffic,
         traffic);
   private final InMemoryTrafficQueue queue = new InMemoryTrafficQueue(InMemoryTrafficQueue.CAPACITY);
   private final IngestTracesHandler ingestTraces = new IngestTracesHandler(traffic, traffic, traffic, queue);
   private final KeepQueuedTracesHandler keepQueuedTraces = new KeepQueuedTracesHandler(queue, traffic, traffic,
         traffic);
   private final ListObservedExchangesHandler listObservedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final SummarizeTrafficReceptionHandler summarizeReception = new SummarizeTrafficReceptionHandler(traffic,
         traffic, traffic, traffic);
   private final TrafficCandidates trafficCandidates = new TrafficCandidates(
         new TrafficFlows(
               new ListTeamContractsHandler(new ApiOwnership(contracts, new IdentifyRepositoryOwnerHandler(contracts)),
                     contracts, new RetrieveDeclaredContractFilesHandler(contracts),
                     new RepositoryDeclaration(contracts), contracts, contracts),
               contractReader, contracts, new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
         listObservedExchanges, new NoPathDecisions());
   private final ListTrafficCandidatesHandler listTrafficCandidates = new ListTrafficCandidatesHandler(
         trafficCandidates);
   private final ProposeTrafficExamplesHandler proposeTrafficExamples = new ProposeTrafficExamplesHandler(
         trafficCandidates, new CandidatesEchoWriter(), new SubmitProposalHandler(proposals::save),
         new RetrieveGenerationSettingsHandler(new InMemoryTeamFolder()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private ReceptionReport report;
   private ProposalReview proposal;
   private List<ApiTrafficCandidates> openedCandidates;
   private Runnable refusedExport;
   private Runnable refusedOpening;

   @Given("le jeton « {word} » délivré à payments-team")
   public void theTokenIssuedToPaymentsTeam(String token) {
      traffic.issue(new TrafficToken(token), PAYMENTS_TEAM);
   }

   @Given("payments-team, dont la configuration lit aussi le corps de réponse sous l'alias « {word} »")
   public void paymentsTeamReadsTheResponseBodyUnderAnAlias(String alias) {
      traffic.configure(PAYMENTS_TEAM, new TrafficSettings(BodyAttributes.withAliases(List.of(), List.of(alias)),
            RetentionPeriod.defaultPeriod()));
   }

   @When("le Collector de payments-team exporte avec le jeton « {word} » une lecture de Millefeuille : « GET \\/pastry\\/Millefeuille », statut {int}, en-tête de réponse « content-type: {word} », corps de réponse « {} »")
   public void theCollectorExportsAMillefeuilleRead(String token, int status, String contentType, String body) {
      ingestTraces.handle(new IngestTraces(token, TraceEncoding.PROTOBUF,
            traffic.payload(List.of(ObservedSpans.httpServer(MILLEFEUILLE, status,
                  Map.of("http.response.header.content-type", contentType), RESPONSE_BODY, Optional.of(body))))));
      report = keepQueuedTraces.handle(new KeepQueuedTraces()).orElseThrow().report();
   }

   @When("le Collector de payments-team exporte {int} spans HTTP serveur et {int} spans de requête base de données")
   public void theCollectorExportsServerAndDatabaseSpans(int servers, int queries) {
      Stream<Span> serverSpans = IntStream.range(0, servers).mapToObj(index -> ObservedSpans.millefeuilleRead());
      Stream<Span> databaseSpans = IntStream.range(0, queries).mapToObj(index -> ObservedSpans.databaseQuery());
      report = export(Stream.concat(serverSpans, databaseSpans).toList());
   }

   @When("le Collector de payments-team exporte {int} spans HTTP serveur « GET \\/pastry\\/Millefeuille », dont {int} portent sous « {word} » le corps « {} » et {int} aucun corps")
   public void theCollectorExportsSpansWithAndWithoutBody(int servers, int withBody, String alias, String body,
         int withoutBody) {
      Stream<Span> carried = IntStream.range(0, withBody)
            .mapToObj(index -> ObservedSpans.httpServer(MILLEFEUILLE, 200, Map.of(), alias, Optional.of(body)));
      Stream<Span> bare = IntStream.range(0, withoutBody)
            .mapToObj(index -> ObservedSpans.httpServer(MILLEFEUILLE, 200, Map.of(), alias, Optional.empty()));
      List<Span> spans = Stream.concat(carried, bare).toList();
      assertEquals(servers, spans.size());
      report = export(spans);
   }

   @When("un Collector exporte avec le jeton « {word} » une lecture de Millefeuille")
   public void aCollectorExportsWithAnUnknownToken(String token) {
      java.io.InputStream payload = traffic.payload(List.of(ObservedSpans.millefeuilleRead()));
      refusedExport = () -> ingestTraces.handle(new IngestTraces(token, TraceEncoding.PROTOBUF, payload));
   }

   @Given("payments-team a reçu {int} lectures de Millefeuille il y a {int} jours")
   public void paymentsTeamReceivedReadsDaysAgo(int reads, int days) {
      traffic.travelTo(InMemoryTraffic.NOW.minus(Duration.ofDays(days)));
      export(IntStream.range(0, reads).mapToObj(index -> ObservedSpans.millefeuilleRead()).toList());
      traffic.travelTo(InMemoryTraffic.NOW);
   }

   @Given("API Pastry 2.0, avec « GET \\/pastry » et « GET \\/pastry\\/\\{name} », dans le fichier « {word} » du dépôt payments\\/api-pastry lié à payments-team")
   public void apiPastryInTheTeamRepository(String file) {
      ContractDocument document = new ContractDocument(file, "contrat API Pastry 2.0 du dépôt");
      contracts.setUp(PAYMENTS_TEAM, new TeamSetup(new ContractSource(PASTRY_REPOSITORY, new ContractFilePattern(file)),
            new DeliveryPlan(DeliveryChannel.named("zip"), Optional.empty())));
      contracts.bind(PAYMENTS_TEAM, new RepositoryScope(Forge.GITHUB, "payments/*"));
      contracts.commit(ContractLocation.of(Forge.GITHUB, PASTRY_REPOSITORY.value(), "main", file), document);
      contractReader.prepare(file, pastryContract());
   }

   @Given("API Pastry 2.0, avec « GET \\/pastry » et « GET \\/pastry\\/\\{name} », importée dans Microcks depuis le dépôt bakery\\/api-pastry que l'administrateur lie à bakery-team")
   public void apiPastryImportedFromBakery() {
      ContractDocument document = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
      contracts.importApi(API_PASTRY, document);
      contracts.importFrom(API_PASTRY, new RepositoryName(Forge.GITHUB, "bakery/api-pastry"));
      contracts.bind(BAKERY_TEAM, new RepositoryScope(Forge.GITHUB, "bakery/api-pastry"));
      contractReader.prepare(document.name(), pastryContract());
   }

   @Given("API Pastry 2.0, avec « GET \\/pastry » et « GET \\/pastry\\/\\{name} », importée seulement dans Microcks")
   public void apiPastryOnlyInMicrocks() {
      ContractDocument document = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
      contracts.importApi(API_PASTRY, document);
      contractReader.prepare(document.name(), pastryContract());
   }

   @Given("API Pastry 2.0 est aussi importée dans Microcks")
   public void apiPastryAlsoInMicrocks() {
      ContractDocument pastry = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
      contracts.importApi(API_PASTRY, pastry);
      contractReader.prepare(pastry.name(), pastryContract());
   }

   @Given("Order API 1.3, avec « GET \\/orders\\/\\{id} », importée dans Microcks")
   public void orderApiInMicrocks() {
      ContractDocument order = new ContractDocument("Order API-1.3.yaml", "contrat Order API 1.3 de Microcks");
      contracts.importApi(ApiIdentity.of("Order API", "1.3"), order);
      contractReader.prepare(order.name(),
            ContractMother.restContract("Order API 1.3", List.of(new OperationKey("GET /orders/{id}"))));
   }

   @Given("payments-team a reçu ces échanges, chacun avec l'en-tête de requête « {word}: {}» :")
   public void paymentsTeamReceivedTheseExchanges(String header, String value, DataTable exchanges) {
      export(exchanges.asMaps().stream()
            .map(row -> ObservedSpans.httpServer(row.get("requête"), Integer.parseInt(row.get("statut")),
                  Map.of("http.request.header." + header, value.strip(), "http.response.header.content-type",
                        row.getOrDefault("type de contenu", "application/json"), "http.request.header.x-request-id",
                        "4bf92f3577b34da6"),
                  RESPONSE_BODY, Optional.ofNullable(row.get("corps de réponse"))))
            .toList());
   }

   @When("Karim ouvre les candidats d'API Pastry 2.0")
   public void karimOpensTheCandidates() {
      openedCandidates = listTrafficCandidates.handle(new ListTrafficCandidates(PAYMENTS_TEAM)).apis();
      String proposalId = "traffic-api-pastry";
      proposeTrafficExamples.handle(new ProposeTrafficExamples(proposalId, PAYMENTS_TEAM, API_PASTRY));
      proposal = retrieveProposal.handle(new RetrieveProposal(new ProposalId(proposalId), PAYMENTS_TEAM));
   }

   @When("Karim ouvre les candidats d'Order API 1.3")
   public void karimOpensTheCandidatesOfOrderApi() {
      refusedOpening = () -> proposeTrafficExamples
            .handle(new ProposeTrafficExamples("traffic-order-api", PAYMENTS_TEAM, ApiIdentity.of("Order API", "1.3")));
   }

   @Then("l'ouverture est refusée : le trafic n'a donné aucun candidat pour Order API 1.3")
   public void theOpeningIsRefused() {
      TrafficCandidatesNotFound refusal = assertThrows(TrafficCandidatesNotFound.class, refusedOpening::run);
      assertEquals(ApiIdentity.of("Order API", "1.3"), refusal.api());
   }

   @Then("payments-team voit {int} échange « {word} {word} », statut {int}, en-tête de réponse « {word}: {word} », corps de réponse « {} »")
   public void paymentsTeamSeesTheExchange(int count, String method, String path, int status, String header,
         String value, String body) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertEquals(count, exchanges.size());
      ObservedExchange exchange = exchanges.get(0);
      assertEquals(List.of(method, path, String.valueOf(status), value, body),
            List.of(exchange.method(), exchange.path(), String.valueOf(exchange.status()),
                  exchange.responseHeaders().get(header), exchange.responseBody().orElseThrow()));
   }

   @Then("claims-team ne voit aucun échange")
   public void claimsTeamSeesNoExchange() {
      assertEquals(List.of(), exchangesOf(CLAIMS_TEAM));
   }

   @Then("payments-team ne voit aucun échange")
   public void paymentsTeamSeesNoExchange() {
      assertEquals(List.of(), exchangesOf(PAYMENTS_TEAM));
   }

   @Then("le rapport de réception compte {int} échanges et {int} spans ignorés")
   public void theReceptionReportCounts(int exchanges, int ignored) {
      assertEquals(List.of(exchanges, ignored), List.of(report.exchanges(), report.ignoredSpans()));
   }

   @Then("payments-team voit {int} échanges")
   public void paymentsTeamSeesExchanges(int count) {
      assertEquals(count, exchangesOf(PAYMENTS_TEAM).size());
   }

   @Then("{int} échanges de payments-team ont pour corps de réponse « {} »")
   public void exchangesCarryTheBody(int count, String body) {
      assertEquals(count, exchangesOf(PAYMENTS_TEAM).stream()
            .filter(exchange -> exchange.responseBody().equals(Optional.of(body))).count());
   }

   @Then("le rapport de réception compte {int} échange incomplet")
   public void theReceptionReportCountsIncomplete(int incomplete) {
      assertEquals(incomplete, report.incomplete());
      assertEquals(incomplete, summary().incomplete());
   }

   @Then("la proposition d'API Pastry 2.0 a ces candidats :")
   public void theProposalHasTheseCandidates(DataTable expected) {
      assertEquals(List.of(API_PASTRY), openedCandidates.stream().map(ApiTrafficCandidates::api).toList());
      assertEquals(
            expected.asMaps().stream()
                  .map(row -> List.of(row.get("opération"), row.get("candidat"), row.get("technique"),
                        row.get("incomplet")))
                  .toList(),
            proposal.items().stream()
                  .map(item -> List.of(item.key().operation().value(), item.key().itemName().value(), item.technique(),
                        item.notes().stream().anyMatch(
                              note -> "IncompleteExchange".equals(note.reason()) && "response.body".equals(note.path()))
                                    ? "oui"
                                    : "non"))
                  .toList());
   }

   @Then("le candidat {word} de « GET \\/pastry\\/\\{name} » a le paramètre name « {} » et le corps de réponse « {} »")
   public void theCandidateHasItsValues(String candidate, String name, String body) {
      String file = proposal.files().get(0).content();
      assertTrue(file.contains("ExampleKey[operation=OperationKey[value=GET /pastry/{name}], name=ExampleName[value="
            + candidate + "]] name=" + name + " "), file);
      assertTrue(file.contains("ExampleValue[json=" + body + "]"), file);
   }

   @Then("aucun fichier proposé ne contient « {word} » ni « {word} »")
   public void noProposedFileHoldsRawTraffic(String header, String secret) {
      assertFalse(proposal.files().isEmpty());
      assertTrue(proposal.files().stream().map(ProposedFile::content).noneMatch(content -> content.contains(header)
            || content.contains(secret) || content.contains("4bf92f3577b34da6") || content.contains("/orders/42")));
   }

   @When("Karim tente d'ouvrir les candidats d'API Pastry 2.0")
   public void karimTriesToOpenTheCandidates() {
      openedCandidates = listTrafficCandidates.handle(new ListTrafficCandidates(PAYMENTS_TEAM)).apis();
      refusedOpening = () -> proposeTrafficExamples
            .handle(new ProposeTrafficExamples("traffic-api-pastry", PAYMENTS_TEAM, API_PASTRY));
   }

   @Then("Order API 1.3, commune, et API Pastry 2.0, de bakery-team, ont des candidats")
   public void bothApisHaveCandidatesWithTheirOwner() {
      assertEquals(
            List.of(List.of(ApiIdentity.of("Order API", "1.3"), ApiOwner.common()),
                  List.of(API_PASTRY, ApiOwner.of(List.of(BAKERY_TEAM)))),
            openedCandidates.stream().map(candidates -> List.<Object>of(candidates.api(), candidates.owner()))
                  .toList());
   }

   @Then("l'ouverture est refusée : API Pastry 2.0 appartient à bakery-team")
   public void theOpeningIsRefusedOwnedByBakery() {
      ApiOwnedByAnotherTeam refusal = assertThrows(ApiOwnedByAnotherTeam.class, refusedOpening::run);
      assertEquals(API_PASTRY, refusal.api());
      assertEquals(List.of(BAKERY_TEAM), refusal.owner().teams());
   }

   @Then("Karim ouvre les candidats d'Order API 1.3, une API commune")
   public void karimOpensTheCommonApiCandidates() {
      proposeTrafficExamples
            .handle(new ProposeTrafficExamples("traffic-order-api", PAYMENTS_TEAM, ApiIdentity.of("Order API", "1.3")));
      assertEquals(ApiIdentity.of("Order API", "1.3"), retrieveProposal
            .handle(new RetrieveProposal(new ProposalId("traffic-order-api"), PAYMENTS_TEAM)).subject().api());
   }

   @Then("seule API Pastry 2.0 a des candidats, lue dans le fichier « {word} » du dépôt de payments-team")
   public void onlyApiPastryHasCandidatesReadFromTheRepository(String file) {
      assertEquals(List.of(List.of(API_PASTRY, "git", file, ApiOwner.of(List.of(PAYMENTS_TEAM)))),
            openedCandidates.stream().map(candidates -> List.<Object>of(candidates.api(), candidates.source(),
                  candidates.contract().name(), candidates.owner())).toList());
   }

   @Then("la proposition d'API Pastry 2.0 ne porte aucun avertissement")
   public void theProposalCarriesNoWarning() {
      assertEquals(List.of(), proposal.notes());
   }

   @Then("le journal de payments-team ne garde plus les lectures d'il y a {int} jours")
   public void theLogForgotTheOldReads(int days) {
      assertEquals(12, traffic.history(PAYMENTS_TEAM).exchanges().count());
      assertEquals(Optional.of(InMemoryTraffic.NOW), traffic.history(PAYMENTS_TEAM)
            .keptSince(InMemoryTraffic.NOW.minus(Duration.ofDays(days + 1L))).lastReceivedAt());
   }

   @When("Foundry oublie le trafic expiré, sans nouvel export")
   public void foundryForgetsExpiredTraffic() {
      forgetExpiredTraffic.handle(new ForgetExpiredTraffic());
   }

   @Then("le journal de payments-team ne garde que les {int} lectures d'hier")
   public void theLogKeepsOnlyYesterday(int reads) {
      assertEquals(List.of(reads, 1),
            List.of(traffic.history(PAYMENTS_TEAM).exchanges().count(), traffic.teamSpaces().size()));
   }

   @Then("l'export est refusé pour jeton inconnu")
   public void theExportIsRefused() {
      assertThrows(TrafficTokenRefused.class, refusedExport::run);
   }

   @Then("le rapport de réception de payments-team compte {int} échanges, {int} spans ignorés et une rétention de {int} jours")
   public void theSummaryCounts(int exchanges, int ignored, int days) {
      TrafficReceptionSummary summary = summary();
      assertEquals(List.of((long) exchanges, (long) ignored, (long) days, (long) InMemoryTraffic.NOW.getEpochSecond()),
            List.of((long) summary.exchanges(), (long) summary.ignoredSpans(), summary.retentionDays(),
                  summary.lastReceivedAt().orElseThrow().getEpochSecond()));
      assertEquals(Optional.of("fdy_••••••••3f2a"), summary.maskedToken());
   }

   private ReceptionReport export(List<Span> spans) {
      ingestTraces.handle(new IngestTraces("fdy_5b0e9c71d4a2e83f2a", TraceEncoding.PROTOBUF, traffic.payload(spans)));
      return keepQueuedTraces.handle(new KeepQueuedTraces()).orElseThrow().report();
   }

   private List<ObservedExchange> exchangesOf(TeamSpaceId teamSpaceId) {
      return listObservedExchanges.handle(new ListObservedExchanges(teamSpaceId));
   }

   private TrafficReceptionSummary summary() {
      return summarizeReception.handle(new SummarizeTrafficReception(PAYMENTS_TEAM));
   }

   private static io.github.qa.foundry.domain.design.RestContract pastryContract() {
      return ContractMother.restContract("API Pastry 2.0",
            List.of(new OperationKey("GET /pastry"), new OperationKey("GET /pastry/{name}")));
   }
}
