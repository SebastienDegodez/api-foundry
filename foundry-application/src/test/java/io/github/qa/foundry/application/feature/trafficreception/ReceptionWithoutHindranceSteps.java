package io.github.qa.foundry.application.feature.trafficreception;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.application.traffic.command.IngestTraces;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTraces;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTracesHandler;
import io.github.qa.foundry.application.traffic.command.KeptTraces;
import io.github.qa.foundry.application.traffic.command.TrafficQueueFull;
import io.github.qa.foundry.application.traffic.command.TrafficReceptionSwitchedOff;
import io.github.qa.foundry.application.traffic.port.QueuedTraces;
import io.github.qa.foundry.application.traffic.port.TraceEncoding;
import io.github.qa.foundry.application.traffic.port.TracesNotReadable;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReception;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReceptionHandler;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.QueueCapacity;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanCount;
import io.github.qa.foundry.domain.traffic.TrafficToken;
import java.time.Duration;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.Supplier;
import java.util.stream.IntStream;

/**
 * Bindings of reception-without-hindrance.feature: the scenarios enter through
 * the commands {@code IngestTraces} and {@code KeepQueuedTraces} and the
 * queries {@code ListObservedExchanges} and {@code SummarizeTrafficReception}
 * of Traffic observation, every gateway an in-memory double
 * ({@link InMemoryTraffic}, {@link InMemoryTrafficQueue}) whose queue is
 * admitted by the domain's {@code QueueCapacity}. The decoding of gRPC and JSON
 * is proven by the foundry-infrastructure and foundry-app tests.
 */
public class ReceptionWithoutHindranceSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS_TEAM = new TeamSpaceId("claims-team");
   private static final Map<TeamSpaceId, String> TOKENS = Map.of(PAYMENTS_TEAM, "fdy_5b0e9c71d4a2e83f2a", CLAIMS_TEAM,
         "fdy_c1a1m5c1a1m5c1a1m5");
   private static final String ECLAIR_BODY = "{\"name\":\"Eclair\",\"price\":3.2}";

   private final InMemoryTraffic traffic = new InMemoryTraffic();
   private InMemoryTrafficQueue queue;
   private IngestTracesHandler ingestTraces;
   private KeepQueuedTracesHandler keepQueuedTraces;
   private final ListObservedExchangesHandler listObservedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final SummarizeTrafficReceptionHandler summarizeReception = new SummarizeTrafficReceptionHandler(traffic,
         traffic, traffic, traffic);

   private Supplier<QueuedTraces> lastExport;
   private List<Span> lastSpans;
   private TeamSpaceId lastTeam;

   @Given("l'administrateur a délivré le jeton « {word} » à payments-team et « {word} » à claims-team")
   public void theAdministratorIssuedTheTokens(String paymentsToken, String claimsToken) {
      traffic.issue(new TrafficToken(paymentsToken), PAYMENTS_TEAM);
      traffic.issue(new TrafficToken(claimsToken), CLAIMS_TEAM);
   }

   @Given("une file de réception de {int} spans")
   public void aReceptionQueueOf(int spans) {
      queue = new InMemoryTrafficQueue(new QueueCapacity(new SpanCount(spans)));
      ingestTraces = new IngestTracesHandler(traffic, traffic, traffic, queue);
      keepQueuedTraces = new KeepQueuedTracesHandler(queue, traffic, traffic, traffic);
   }

   @Given("la file de réception tient déjà {int} spans de {word}")
   public void theQueueAlreadyHolds(int spans, String team) {
      export(new TeamSpaceId(team), TraceEncoding.PROTOBUF, eclairReads(spans)).get();
      assertEquals(new SpanCount(spans), queue.all());
   }

   @Given("payments-team, dont la configuration coupe la réception")
   public void paymentsTeamSwitchedItsReceptionOff() {
      traffic.switchOff(PAYMENTS_TEAM);
   }

   @When("le Collector de payments-team exporte une lecture d'Eclair en protobuf, puis la même en JSON")
   public void theCollectorExportsTheSameReadInBothEncodings() {
      export(PAYMENTS_TEAM, TraceEncoding.PROTOBUF, eclairReads(1)).get();
      export(PAYMENTS_TEAM, TraceEncoding.JSON, eclairReads(1)).get();
   }

   @When("le Collector de payments-team exporte une lecture d'Eclair en JSON annoncée comme du protobuf")
   public void theCollectorExportsJsonAnnouncedAsProtobuf() {
      List<Span> spans = eclairReads(1);
      java.io.InputStream json = traffic.payload(TraceEncoding.JSON, spans);
      lastExport = () -> ingestTraces.handle(new IngestTraces(TOKENS.get(PAYMENTS_TEAM), TraceEncoding.PROTOBUF, json));
   }

   @When("le Collector de payments-team exporte une lecture d'Eclair en protobuf")
   public void theCollectorExportsAnEclairRead() {
      export(PAYMENTS_TEAM, TraceEncoding.PROTOBUF, eclairReads(1));
   }

   @When("le Collector de {word} exporte {int} lecture(s) d'Eclair")
   public void theCollectorExportsEclairReads(String team, int reads) {
      export(new TeamSpaceId(team), TraceEncoding.PROTOBUF, eclairReads(reads));
   }

   @When("le Collector de payments-team rejoue le même export")
   public void theCollectorReplaysTheSameExport() {
      export(lastTeam, TraceEncoding.PROTOBUF, lastSpans).get();
   }

   @When("Foundry garde les exports de la file")
   public void foundryKeepsTheQueuedExports() {
      Optional<KeptTraces> kept = keepQueuedTraces.handle(new KeepQueuedTraces());
      while (kept.isPresent()) {
         kept = keepQueuedTraces.handle(new KeepQueuedTraces());
      }
   }

   @Then("payments-team voit {int} échanges identiques « {word} {word} », statut {int}, corps de réponse « {} »")
   public void paymentsTeamSeesIdenticalExchanges(int count, String method, String path, int status, String body) {
      List<ObservedExchange> exchanges = exchangesOf(PAYMENTS_TEAM);
      assertEquals(count, exchanges.size());
      assertEquals(1, exchanges.stream().distinct().count(), exchanges.toString());
      ObservedExchange exchange = exchanges.get(0);
      assertEquals(List.of(method, path, String.valueOf(status), body), List.of(exchange.method(), exchange.path(),
            String.valueOf(exchange.status()), exchange.responseBody().orElseThrow()));
   }

   @Then("l'export est refusé comme illisible")
   public void theExportIsRefusedAsNotReadable() {
      assertThrows(TracesNotReadable.class, lastExport::get);
   }

   @Then("l'export est refusé temporairement, avec un délai de reprise de {int} seconde(s)")
   public void theExportIsRefusedForNow(int seconds) {
      SpanCount before = queue.all();
      TrafficQueueFull refusal = assertThrows(TrafficQueueFull.class, lastExport::get);
      assertEquals(Duration.ofSeconds(seconds), refusal.retryAfter());
      assertEquals(before, queue.all());
   }

   @Then("l'export est refusé : la réception de payments-team est coupée, avec un délai de reprise de {int} secondes")
   public void theExportIsRefusedSwitchedOff(int seconds) {
      TrafficReceptionSwitchedOff refusal = assertThrows(TrafficReceptionSwitchedOff.class, lastExport::get);
      assertEquals(PAYMENTS_TEAM, refusal.teamSpaceId());
      assertEquals(Duration.ofSeconds(seconds), refusal.retryAfter());
   }

   @Then("l'export n'a pas été lu")
   public void theExportWasNotRead() {
      assertEquals(0, traffic.read());
   }

   @Then("l'export est mis en file")
   public void theExportIsQueued() {
      SpanCount before = queue.of(lastTeam);
      QueuedTraces queued = lastExport.get();
      assertEquals(List.of(lastTeam, new SpanCount(lastSpans.size()), before.plus(new SpanCount(lastSpans.size()))),
            List.of(queued.teamSpaceId(), queued.spans().count(), queue.of(lastTeam)));
   }

   @Then("la file de réception tient {int} spans")
   public void theQueueHolds(int spans) {
      assertEquals(new SpanCount(spans), queue.all());
   }

   @Then("la file de réception ne tient aucun span")
   public void theQueueHoldsNoSpan() {
      assertTrue(queue.all().isNone(), queue.all().toString());
   }

   @Then("payments-team ne voit aucun échange reçu")
   public void paymentsTeamSeesNoExchange() {
      assertEquals(List.of(), exchangesOf(PAYMENTS_TEAM));
   }

   @Then("{word} voit {int} échanges reçus")
   public void teamSeesExchanges(String team, int count) {
      assertEquals(count, exchangesOf(new TeamSpaceId(team)).size());
   }

   @Then("le récepteur de payments-team se montre coupé")
   public void theListenerShowsItSwitchedOff() {
      assertTrue(summarizeReception.handle(new SummarizeTrafficReception(PAYMENTS_TEAM)).switchedOff());
      assertEquals(false, summarizeReception.handle(new SummarizeTrafficReception(CLAIMS_TEAM)).switchedOff());
   }

   /**
    * Prepares the export of these spans by the team's Collector; the scenario
    * sends it, or expects it refused, through {@link #lastExport}.
    */
   private Supplier<QueuedTraces> export(TeamSpaceId team, TraceEncoding encoding, List<Span> spans) {
      java.io.InputStream payload = traffic.payload(encoding, spans);
      lastTeam = team;
      lastSpans = spans;
      lastExport = () -> ingestTraces.handle(new IngestTraces(TOKENS.get(team), encoding, payload));
      return lastExport;
   }

   private List<ObservedExchange> exchangesOf(TeamSpaceId teamSpaceId) {
      return listObservedExchanges.handle(new ListObservedExchanges(teamSpaceId));
   }

   private static List<Span> eclairReads(int reads) {
      return IntStream.range(0, reads)
            .mapToObj(index -> ObservedSpans.httpServer("GET /pastry/Eclair", 200,
                  Map.of("http.response.header.content-type", "application/json"), "http.response.body.content",
                  Optional.of(ECLAIR_BODY)))
            .toList();
   }
}
