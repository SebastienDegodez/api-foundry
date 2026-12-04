package io.github.qa.foundry.application.feature.unstableandmaskedfields;

import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.Optional;
import java.util.Map;
import java.math.BigDecimal;
import io.github.qa.foundry.domain.proposal.ConfidenceScore;
import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamples;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.feature.trafficdeduplication.InMemoryObservedCalls;
import io.github.qa.foundry.application.feature.trafficreception.InMemoryContracts;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ValueProvenance;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.math.BigInteger;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.UUID;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Bindings of unstable-and-masked-fields.feature: the scenarios enter through
 * Test design's {@code ProposeTrafficExamples}, which reads the candidates of
 * {@code ListTrafficCandidates} and, for a masked value, the generation
 * settings of Team context's {@code RetrieveGenerationSettings}, wired as the
 * composition root wires them; they read the proposal back through
 * {@code RetrieveProposal} and the written examples through the
 * {@code ApiExamplesWriter} port ({@link WrittenExamples}). The exchanges come
 * from Traffic observation's {@code ListObservedExchanges} over an in-memory
 * log, the contract from an in-memory Microcks ({@link PaymentsContract}), the
 * team's seed and dictionaries from an in-memory team folder. Scenario names
 * start with their number (S1_, S2_) so that
 * {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class UnstableAndMaskedFieldsSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final ApiIdentity PAYMENTS_API = ApiIdentity.of("Payments API", "1.0");
   private static final String MASKED_VALUE_TO_COMPLETE = "MaskedValueToComplete";
   private static final String OBSERVED = "non tracée";

   private final InMemoryObservedCalls traffic = new InMemoryObservedCalls();
   private final InMemoryContracts contracts = new InMemoryContracts();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final WrittenExamples written = new WrittenExamples();
   private final ProposeTrafficExamplesHandler proposeTrafficExamples = new ProposeTrafficExamplesHandler(
         new TrafficCandidates(new TrafficFlows(
               new ListTeamContractsHandler(new ApiOwnership(contracts, new IdentifyRepositoryOwnerHandler(contracts)),
                     contracts, new RetrieveDeclaredContractFilesHandler(contracts),
                     new RepositoryDeclaration(contracts), contracts, contracts),
               contractReader, contracts, new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
               new ListObservedExchangesHandler(traffic, traffic, traffic), new NoPathDecisions()),
         written, new SubmitProposalHandler(proposals::save), new RetrieveGenerationSettingsHandler(teamFolder),
         new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private ProposalReview proposal;

   @Given("payments-team a la graine {int}")
   public void paymentsTeamHasTheSeed(int seed) {
      teamFolder.configure(PAYMENTS_TEAM, String.valueOf(seed));
   }

   @Given("payments-team n'a pas de graine")
   public void paymentsTeamHasNoSeed() {
      teamFolder.configureWithoutSeed(PAYMENTS_TEAM);
   }

   @Given("^Payments API 1.0, commune, dont « GET /payments/\\{id} » répond 200 un paiement .*$")
   public void paymentsApi() {
      ContractDocument document = new ContractDocument("Payments API-1.0.yaml", "contrat Payments API 1.0 de Microcks");
      contracts.importApi(PAYMENTS_API, document);
      contractReader.prepare(document.name(), PaymentsContract.contract());
   }

   @Given("^le dictionnaire « ([^»]+) » de payments-team donne « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")
   public void theTeamDictionaryGives(String file, String first, String second, String field) {
      teamFolder.addDictionary(PAYMENTS_TEAM, file, field, List.of(first, second));
   }

   @Given("^payments-team a observé (\\d+) lectures « GET (/payments/[^»]+) » répondant 200 le status « ([^»]+) », chacune avec un createdAt et un requestId nouveaux$")
   public void readsRenewingCreatedAtAndRequestId(int calls, String path, String status) {
      IntStream.range(0, calls).forEach(call -> traffic.receive(PAYMENTS_TEAM, 1, "GET " + path, 200, "",
            payment(path, status, "2026-12-04T09:%02d:%02dZ".formatted(call / 60, call % 60), requestId(call))));
   }

   @Given("^payments-team a observé (\\d+) lectures « GET (/payments/[^»]+) » répondant 200 le status « ([^»]+) », chacune avec le createdAt « ([^»]+) » et un requestId nouveau$")
   public void readsKeepingCreatedAt(int calls, String path, String status, String createdAt) {
      IntStream.range(0, calls).forEach(call -> traffic.receive(PAYMENTS_TEAM, 1, "GET " + path, 200, "",
            payment(path, status, createdAt, requestId(call))));
   }

   @Given("^payments-team a observé (\\d+) créations « POST /payments » répondant 201, dont le corps envoie « customer.email » « ([^»]+) », « customer.name » « ([^»]+) » et « iban » « ([^»]+) »$")
   public void creations(int calls, String email, String name, String iban) {
      traffic.receive(PAYMENTS_TEAM, calls, "POST /payments", 201,
            "{\"customer\":{\"email\":\"%s\",\"name\":\"%s\"},\"iban\":\"%s\"}".formatted(email, name, iban),
            "{\"id\":\"P-1\",\"status\":\"PENDING\"}");
   }

   @When("Claire demande les exemples de Payments API 1.0 depuis le trafic")
   public void claireAsksForTheExamplesFromTraffic() {
      proposeTrafficExamples.handle(new ProposeTrafficExamples("traffic-payments", PAYMENTS_TEAM, PAYMENTS_API));
      proposal = retrieveProposal.handle(new RetrieveProposal(new ProposalId("traffic-payments"), PAYMENTS_TEAM));
   }

   @Then("^l'exemple proposé de « ([^»]+) » répond :$")
   public void theProposedExampleAnswers(String operation, DataTable expected) {
      String body = written.only(operation).response().payload().orElseThrow().body().orElseThrow().json();
      ProposalReview.Item item = item(operation);
      expected.asMaps().forEach(row -> {
         String field = row.get("champ");
         assertEquals(row.get("valeur"), member(body, field), field + " in " + body);
         assertEquals(row.get("origine"), origin(item, "response.body." + field), field + " in " + item.values());
      });
   }

   @Then("^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » est une adresse du domaine example.com$")
   public void theFieldIsAnAddressOfExampleCom(String operation, String field) {
      String email = requestMember(operation, field);
      assertTrue(email.matches("[a-z0-9.-]+@example\\.com"), email);
   }

   @Then("^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » est un IBAN dont la clé de contrôle mod 97 est valide$")
   public void theFieldIsAnIbanWithAValidKey(String operation, String field) {
      String iban = requestMember(operation, field).replace(" ", "");
      assertTrue(iban.matches("[A-Z]{2}[0-9]{2}[A-Z0-9]{11,30}"), iban);
      String rearranged = iban.substring(4) + iban.substring(0, 4);
      StringBuilder digits = new StringBuilder();
      rearranged.chars().forEach(character -> digits.append(Character.getNumericValue(character)));
      assertEquals(BigInteger.ONE, new BigInteger(digits.toString()).mod(BigInteger.valueOf(97)), iban);
   }

   @Then("^l'origine de « ([^»]+) » et de « ([^»]+) » est « ([^»]+) »$")
   public void theOriginsOfBothFieldsAre(String first, String second, String origin) {
      ProposalReview.Item item = item("POST /payments");
      assertEquals(origin, origin(item, "request.body." + first), item.values().toString());
      assertEquals(origin, origin(item, "request.body." + second), item.values().toString());
   }

   @Then("^aucun champ de l'exemple proposé de « ([^»]+) » n'est signalé à compléter$")
   public void noFieldIsFlaggedToComplete(String operation) {
      assertEquals(List.of(), toComplete(item(operation)));
   }

   @Then("^dans l'exemple proposé de « ([^»]+) », (\\d+) champ est signalé à compléter : « ([^»]+) »$")
   public void oneFieldIsFlaggedToComplete(String operation, int count, String path) {
      List<String> flagged = toComplete(item(operation));
      assertEquals(List.of(path), flagged);
      assertEquals(count, flagged.size());
   }

   @Then("^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » garde la valeur reçue « ([^»]+) »$")
   public void theFieldKeepsTheReceivedValue(String operation, String field, String received) {
      assertEquals(received, requestMember(operation, field));
      assertEquals("traffic masked", origin(item(operation), "request.body." + field));
   }

   @Then("^dans l'exemple proposé de « ([^»]+) », « ([^»]+) » vaut « ([^»]+) » ou « ([^»]+) », d'origine « ([^»]+) »$")
   public void theFieldIsOneOf(String operation, String field, String first, String second, String origin) {
      String value = requestMember(operation, field);
      assertTrue(List.of(first, second).contains(value), value);
      assertEquals(origin, origin(item(operation), "request.body." + field));
   }

   @Then("la proposition indique qu'il manque une graine pour remplacer les valeurs masquées")
   public void theProposalTellsASeedIsMissing() {
      assertEquals(List.of("MaskedValuesWithoutSeed"), proposal.notes().stream().map(ProposalNote::reason).toList());
   }

   // confidence-score.feature S9, S10: every value of a traffic item is weighed
   @Then("^le score de confiance de l'exemple proposé de « ([^»]+) » est (\\d\\.\\d{2}), détaillé :$")
   public void theConfidenceScoreIs(String operation, String score, DataTable expected) {
      ConfidenceScore confidence = item(operation).confidence();
      assertEquals(Optional.of(new BigDecimal(score)), confidence.score());
      List<BigDecimal> contributions = confidence.contributions();
      assertEquals(expected.asMaps(),
            IntStream.range(0, contributions.size())
                  .mapToObj(index -> Map.of("origine", confidence.shares().get(index).kind().text(), "valeurs",
                        String.valueOf(confidence.shares().get(index).values()), "contribution",
                        contributions.get(index).toPlainString()))
                  .toList());
   }

   private ProposalReview.Item item(String operation) {
      return proposal.items().stream().filter(item -> item.key().operation().value().equals(operation)).findFirst()
            .orElseThrow(() -> new AssertionError("no item of " + operation + " in " + proposal.items()));
   }

   private String requestMember(String operation, String field) {
      String body = written.only(operation).request().body().orElseThrow().json();
      return member(body, field);
   }

   /**
    * The origin of the value at that path, or « observée » when none is traced.
    */
   private static String origin(ProposalReview.Item item, String path) {
      return item.values().stream().filter(value -> value.path().equals(path)).map(ValueProvenance::origin).findFirst()
            .orElse(OBSERVED);
   }

   private static List<String> toComplete(ProposalReview.Item item) {
      return item.notes().stream().filter(note -> MASKED_VALUE_TO_COMPLETE.equals(note.reason())).map(ItemNote::path)
            .toList();
   }

   /**
    * The text of the member named by the last name of {@code field} in a compact
    * JSON body whose member names are unique, as the bodies of these scenarios
    * are.
    */
   private static String member(String body, String field) {
      String name = field.substring(field.lastIndexOf('.') + 1);
      Matcher member = Pattern.compile("\"" + Pattern.quote(name) + "\":\"((?:[^\"\\\\]|\\\\.)*)\"").matcher(body);
      assertTrue(member.find(), name + " in " + body);
      return member.group(1);
   }

   private static String payment(String path, String status, String createdAt, String requestId) {
      return "{\"id\":\"%s\",\"status\":\"%s\",\"createdAt\":\"%s\",\"requestId\":\"%s\"}"
            .formatted(path.substring(path.lastIndexOf('/') + 1), status, createdAt, requestId);
   }

   private static String requestId(int call) {
      return UUID.nameUUIDFromBytes(("request-" + call).getBytes(StandardCharsets.UTF_8)).toString();
   }

   /**
    * The examples the proposal wrote, kept as the {@code ApiExamplesWriter} port
    * received them; the APIExamples YAML writer itself is proven by the
    * foundry-infrastructure tests.
    */
   private static final class WrittenExamples implements ApiExamplesWriter {
      private ExampleSet examples = new ExampleSet(List.of());

      @Override
      public String write(ApiIdentity api, ExampleSet written) {
         examples = written;
         return api.displayName();
      }

      Example only(String operation) {
         List<Example> found = examples.stream().filter(example -> example.operation().value().equals(operation))
               .toList();
         assertEquals(1, found.size(), "one example of " + operation + ": " + found);
         return found.getFirst();
      }
   }
}
