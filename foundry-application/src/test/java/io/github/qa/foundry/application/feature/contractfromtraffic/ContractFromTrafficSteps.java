package io.github.qa.foundry.application.feature.contractfromtraffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContract;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.ConsolidatedOperationView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.InferredFieldView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.PatternToConfirmView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.TypeCountView;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.TrafficFlowBound;
import io.github.qa.foundry.application.design.api.TrafficFlowNotFound;
import io.github.qa.foundry.application.design.command.ConfirmPathPattern;
import io.github.qa.foundry.application.design.command.ConfirmPathPatternHandler;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.contractfromtraffic.OrdersTraffic.Call;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.proposal.api.CheckVerdict;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficContract;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficContractHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficContract;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficContractHandler;
import io.github.qa.foundry.application.proposal.query.TrafficContractEmpty;
import io.github.qa.foundry.application.proposal.query.TrafficContractFile;
import io.github.qa.foundry.application.proposal.query.TrafficContractOutdated;
import io.github.qa.foundry.application.proposal.query.TrafficContractPreview;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.ContractReferences;
import io.github.qa.foundry.domain.contract.ContractTerms;
import io.github.qa.foundry.domain.contract.OperationOutlines;
import io.github.qa.foundry.domain.contract.OutlineBody;
import io.github.qa.foundry.domain.contract.PropertyNames;
import io.github.qa.foundry.domain.design.Decider;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import java.util.List;
import java.util.Set;
import java.util.function.Supplier;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Bindings of contract-from-traffic.feature: the Collector's exports are kept
 * in the in-memory {@link OrdersTraffic} as the OTLP reception keeps them; the
 * scenarios enter through Test design's {@code ConsolidateTrafficContract} and
 * {@code ConfirmPathPattern}, and Proposal and decision's
 * {@code PreviewTrafficContract} and {@code DownloadTrafficContract}, wired as
 * the composition root wires them. Microcks is the in-memory
 * {@link CorrectionSources}; the document is written by {@link FlatDocuments},
 * one line per scalar, the YAML writer and swagger-parser being proven by the
 * foundry-infrastructure tests; the checks pass
 * ({@link ScriptedDeliveryChecks}). Scenario names start with their number
 * (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs one scenario.
 */
public class ContractFromTrafficSteps {
   private static final TeamSpaceId ORDERS_TEAM = new TeamSpaceId("orders-team");
   private static final Decider KARIM = new Decider("karim");
   private static final String REQUEST_SCHEMA = "paths > /orders > post > requestBody > content > application/json"
         + " > schema";
   private static final String PASSWORD = "Sup3rS3cret!";
   private static final String TOKEN = "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJrYXJpbSJ9.c2lnbmF0dXJlLXZhbHVl";
   private static final String KEY = "AKIAIOSFODNN7EXAMPLE";

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final OrdersTraffic traffic = new OrdersTraffic();
   private final KarimDecisions decisions = new KarimDecisions();
   private final ListObservedExchangesHandler observedExchanges = new ListObservedExchangesHandler(traffic, traffic,
         traffic);
   private final ListTeamContractsHandler teamContracts = new ListTeamContractsHandler(
         new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), sources,
         new RetrieveDeclaredContractFilesHandler(sources), new RepositoryDeclaration(sources), sources, sources);
   private final PathPatterns patterns = new PathPatterns(teamContracts, contractReader, observedExchanges,
         new RetrieveTeamDictionariesHandler(decisions), decisions);
   private final ConfirmPathPatternHandler confirm = new ConfirmPathPatternHandler(
         new ListPathPatternsHandler(patterns), decisions, decisions);
   private final ConsolidateTrafficContractHandler consolidate = new ConsolidateTrafficContractHandler(
         new TrafficFlows(teamContracts, contractReader, sources,
               new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
         observedExchanges, patterns, new FlatDocuments());
   private final ScriptedDeliveryChecks checks = new ScriptedDeliveryChecks();
   private final KeptPreviews previews = new KeptPreviews();
   private final PreviewTrafficContractHandler preview = new PreviewTrafficContractHandler(consolidate, checks,
         previews);
   private final DownloadTrafficContractHandler download = new DownloadTrafficContractHandler(previews, checks);

   private ConsolidatedContract consolidated;
   private TrafficContractPreview previewed;
   private TrafficContractFile downloaded;
   private RuntimeException refusal;

   @Given("Order API 1.3, avec « POST \\/orders », importée dans Microcks avec le label « foundry-service-name=orders-svc »")
   public void orderApiLabelled() {
      ApiIdentity api = ApiIdentity.of("Order API", "1.3");
      sources.importApi(api, "Order API-1.3.yaml", "contrat Order API 1.3",
            new ContractOutline(api, new OutlineBody(new OperationOutlines(List.of()),
                  new ContractTerms(new ContractReferences(List.of(), Set.of()), new PropertyNames(List.of())))));
      contractReader.prepare("Order API-1.3.yaml",
            ContractMother.restContract(api.displayName(), List.of(new OperationKey("POST /orders"))));
      sources.label(api, "foundry-service-name=orders-svc");
   }

   @Given("le Collector de orders-team qui exporte {int} créations « POST \\/orders » du service « {word} », chacune avec customer.id, dont {int} avec customer.email")
   public void ordersWithEmails(int count, String service, int withEmail) {
      traffic.export(ORDERS_TEAM, service,
            IntStream.range(0, count)
                  .mapToObj(index -> created(index,
                        index < withEmail
                              ? "{\"customer\":{\"id\":\"C-" + index + "\",\"email\":\"client" + index
                                    + "@example.com\"},\"quantity\":2}"
                              : "{\"customer\":{\"id\":\"C-" + index + "\"},\"quantity\":2}"))
                  .toList());
   }

   @Given("le Collector de orders-team qui exporte {int} créations « POST \\/orders » du service « {word} », dont {int} avec une quantity en nombre et {int} en texte")
   public void ordersWithQuantities(int count, String service, int numbers, int texts) {
      traffic.export(ORDERS_TEAM, service,
            IntStream
                  .range(0,
                        count)
                  .mapToObj(index -> created(index, "{\"customer\":{\"id\":\"C-" + index + "\"},\"quantity\":"
                        + (index < numbers ? String.valueOf(index % 5 + 1) : "\"deux\"") + "}"))
                  .toList());
   }

   @Given("le Collector de orders-team qui exporte {int} créations « POST \\/orders » du service « {word} », dont {int} avec un amount en nombre et {int} avec un amount masqué « *** »")
   public void ordersWithMaskedAmounts(int count, String service, int numbers, int masked) {
      traffic.export(ORDERS_TEAM, service, IntStream.range(0, count).mapToObj(index -> created(index,
            "{\"customer\":{\"id\":\"C-" + index + "\"},\"amount\":" + (index < numbers ? "12.5" : "\"***\"") + "}"))
            .toList());
   }

   @Given("le Collector de orders-team qui exporte aussi des créations hostiles de « {word} » : un corps tronqué, le nombre « 1e99999999999 », 200 tableaux imbriqués, un mot de passe, un jeton JWT et la clé « api_key » en requête")
   public void hostileOrders(String service) {
      traffic.export(ORDERS_TEAM, service,
            List.of(created(90, "{\"customer\":{\"id\":\"C-90\""), created(91, "{\"quantity\":1e99999999999}"),
                  created(92, "{\"deep\":" + "[".repeat(200) + "]".repeat(200) + "}"),
                  created(93, "{\"password\":\"" + PASSWORD + "\"}"),
                  created(94, "{\"token\":\"" + TOKEN + "\"}").withQuery("api_key=" + KEY + "&page=2")));
   }

   @Given("le Collector de shop-team qui exporte {int} créations « POST \\/orders » du service « {word} »")
   public void shopTeamOrders(int count, String service) {
      traffic.export(new TeamSpaceId("shop-team"), service,
            IntStream.range(0, count).mapToObj(index -> created(index, "{\"basket\":\"B-" + index + "\"}")).toList());
   }

   @Given("le Collector de orders-team qui exporte les lectures « GET {word} », « GET {word} » et « GET {word} » du service « {word} »")
   public void reads(String first, String second, String third, String service) {
      traffic.export(ORDERS_TEAM, service, List.of(read(first), read(second), read(third)));
   }

   @Given("Karim qui confirme le motif « {word} »")
   public void karimConfirms(String pattern) {
      confirm.handle(new ConfirmPathPattern(ORDERS_TEAM, pattern, KARIM));
   }

   @Given("Karim qui confirme les motifs « {word} » et « {word} »")
   public void karimConfirmsBoth(String first, String second) {
      karimConfirms(first);
      karimConfirms(second);
   }

   @When("Karim demande la consolidation du flux « {word} »")
   public void karimConsolidates(String flow) {
      refusal = null;
      consolidated = attempt(() -> consolidate.handle(new ConsolidateTrafficContract(ORDERS_TEAM, flow)));
   }

   @When("Karim télécharge l'OpenAPI du flux « {word} » sans l'avoir prévisualisé")
   public void karimDownloadsUnpreviewed(String flow) {
      refusal = null;
      downloaded = attempt(() -> download.handle(new DownloadTrafficContract(ORDERS_TEAM, flow, "")));
   }

   @When("Karim prévisualise l'OpenAPI du flux « {word} »")
   public void karimPreviews(String flow) {
      refusal = null;
      previewed = attempt(() -> preview.handle(new PreviewTrafficContract(ORDERS_TEAM, flow)));
   }

   @When("Karim télécharge l'OpenAPI qu'il a prévisualisé")
   public void karimDownloadsPreviewed() {
      refusal = null;
      downloaded = attempt(() -> download
            .handle(new DownloadTrafficContract(ORDERS_TEAM, previewed.contract().flow(), previewed.digest())));
   }

   @When("Karim télécharge l'OpenAPI du flux « {word} » après l'avoir prévisualisé")
   public void karimPreviewsThenDownloads(String flow) {
      karimPreviews(flow);
      if (refusal == null) {
         karimDownloadsPreviewed();
      }
   }

   @Then("le champ « {word} » du corps de requête de « POST \\/orders » est obligatoire, présent {int} fois sur {int}")
   public void requiredField(String path, int present, int of) {
      InferredFieldView field = requestField(path);
      assertTrue(field.required(), path + " should be required: " + field);
      assertEquals(present, field.present(), path);
      assertEquals(of, field.of(), path);
   }

   @Then("le champ « {word} » du corps de requête de « POST \\/orders » est facultatif, présent {int} fois sur {int}")
   public void optionalField(String path, int present, int of) {
      InferredFieldView field = requestField(path);
      assertFalse(field.required(), path + " should be optional: " + field);
      assertEquals(present, field.present(), path);
      assertEquals(of, field.of(), path);
   }

   @Then("l'OpenAPI proposé exige « {word} » et non « {word} » dans le customer de la requête de « POST \\/orders »")
   public void customerRequires(String required, String optional) {
      assertEquals(List.of(REQUEST_SCHEMA + " > properties > customer > required[0]: " + required),
            consolidated.document().lines()
                  .filter(line -> line.startsWith(REQUEST_SCHEMA + " > properties > customer > required[")).toList(),
            consolidated.document());
      assertTrue(
            consolidated.document()
                  .contains(REQUEST_SCHEMA + " > properties > customer > properties > " + optional + " > type: string"),
            consolidated.document());
   }

   @Then("le champ « {word} » du corps de requête de « POST \\/orders » est en conflit : integer {int} fois sur {int}, string {int} fois sur {int}")
   public void conflictingField(String path, int numbers, int of, int texts, int sameOf) {
      InferredFieldView field = requestField(path);
      assertTrue(field.conflict(), path + " should conflict: " + field);
      assertEquals(List.of(new TypeCountView("integer", numbers), new TypeCountView("string", texts)), field.types());
      assertEquals(of, field.of(), path);
      assertEquals(sameOf, field.present(), path);
   }

   @Then("l'OpenAPI proposé ne donne aucun type à « {word} » et signale le conflit integer {int}, string {int}")
   public void conflictInDocument(String name, int numbers, int texts) {
      String at = REQUEST_SCHEMA + " > properties > " + name;
      assertEquals(List.of(at + " > x-foundry-type-conflict[0] > type: integer",
            at + " > x-foundry-type-conflict[0] > count: " + numbers,
            at + " > x-foundry-type-conflict[1] > type: string",
            at + " > x-foundry-type-conflict[1] > count: " + texts), lines(at), consolidated.document());
   }

   @Then("l'OpenAPI 3.1 proposé a exactement les chemins « {word} » et « {word} »")
   public void documentPaths(String first, String second) {
      assertTrue(consolidated.document().startsWith("openapi: 3.1.0\n"), consolidated.document());
      assertEquals(List.of(first, second), paths(consolidated.document()));
   }

   @Then("l'OpenAPI 3.1 proposé a exactement le chemin « {word} »")
   public void documentPath(String path) {
      assertEquals(List.of(path), paths(consolidated.document()));
   }

   @Then("« GET {word} » a le paramètre de chemin obligatoire « {word} »")
   public void pathParameter(String path, String name) {
      String at = "paths > " + path + " > get > parameters[0]";
      assertEquals(List.of(at + " > name: " + name, at + " > in: path", at + " > required: true",
            at + " > schema > type: string"), lines(at), consolidated.document());
   }

   @Then("« GET {word} » compte {int} appels et « GET {word} » {int} appel")
   public void callsOf(String first, int firstCalls, String second, int secondCalls) {
      assertEquals(firstCalls, operation("GET", first).calls());
      assertEquals(secondCalls, operation("GET", second).calls());
   }

   @Then("« POST {word} » compte {int} appels")
   public void postCalls(String path, int calls) {
      assertEquals(calls, operation("POST", path).calls());
   }

   @Then("le motif « GET {word} » est à confirmer, avec {int} appels")
   public void toConfirm(String pattern, int calls) {
      assertEquals(List.of(new PatternToConfirmView("GET", pattern, calls)), consolidated.toConfirm());
   }

   @Then("le téléchargement est refusé : l'OpenAPI de « {word} » n'est plus celui prévisualisé")
   public void outdated(String flow) {
      assertEquals(flow, assertInstanceOf(TrafficContractOutdated.class, refusal).flow());
   }

   @Then("le téléchargement est refusé : l'OpenAPI de « {word} » n'a encore aucune opération")
   public void empty(String flow) {
      assertEquals(flow, assertInstanceOf(TrafficContractEmpty.class, refusal).flow());
   }

   @Then("la prévisualisation montre le fichier « {word} » et le contrôle « {word} » réussi")
   public void previewShows(String file, String check) {
      assertEquals(file, previewed.file());
      assertEquals(64, previewed.digest().length(), previewed.digest());
      assertTrue(previewed.checks().deliverable(), previewed.checks().toString());
      assertEquals(List.of("passed"), previewed.checks().checks().stream()
            .filter(verdict -> verdict.check().equals(check)).map(CheckVerdict::outcome).toList());
      assertTrue(previewed.contract().document().contains("paths > /orders > post"), previewed.contract().document());
   }

   @Then("le fichier téléchargé est « {word} » et son contenu est le document prévisualisé")
   public void downloadedFile(String name) {
      assertEquals(name, downloaded.name());
      assertEquals(previewed.contract().document(), downloaded.content());
   }

   @When("le Collector de orders-team exporte ensuite {int} créations « POST \\/orders » de « {word} » sans customer")
   public void laterOrders(int count, String service) {
      traffic.export(ORDERS_TEAM, service,
            IntStream.range(0, count).mapToObj(index -> created(100 + index, "{\"quantity\":2}")).toList());
   }

   @When("la mémoire de trafic de orders-team, pleine, oublie la réception des 40 premières créations")
   public void logForgets() {
      traffic.forgetOldest(ORDERS_TEAM, 1);
   }

   @Then("le document prévisualisé ne rend plus « customer » obligatoire")
   public void customerNoLongerRequired() {
      assertEquals(
            List.of(REQUEST_SCHEMA + " > required[0]: quantity"), previewed.contract().document().lines()
                  .filter(line -> line.startsWith(REQUEST_SCHEMA + " > required[")).toList(),
            previewed.contract().document());
   }

   @Then("le fichier téléchargé n'a que le chemin « {word} »")
   public void downloadedPaths(String path) {
      assertEquals(List.of(path), paths(downloaded.content()));
   }

   @Then("la consolidation est refusée : « {word} » est rattaché à Order API 1.3")
   public void bound(String flow) {
      TrafficFlowBound bound = assertInstanceOf(TrafficFlowBound.class, refusal);
      assertEquals(flow, bound.flow());
      assertEquals(ApiIdentity.of("Order API", "1.3"), bound.api());
   }

   @Then("la consolidation est refusée : orders-team n'a aucun trafic de « {word} »")
   public void notFound(String flow) {
      assertEquals(flow, assertInstanceOf(TrafficFlowNotFound.class, refusal).flow());
   }

   @Then("le champ « {word} » du corps de requête de « POST \\/orders » est obligatoire, présent {int} fois sur {int}, de type number sans conflit")
   public void requiredNumber(String path, int present, int of) {
      requiredField(path, present, of);
      InferredFieldView field = requestField(path);
      assertFalse(field.conflict(), field.toString());
      assertEquals(List.of(new TypeCountView("number", present - 2)), field.types());
      assertTrue(consolidated.document().contains(REQUEST_SCHEMA + " > properties > " + path + " > type: number"),
            consolidated.document());
   }

   @Then("l'OpenAPI proposé ne contient aucune valeur observée")
   public void noObservedValue() {
      String document = consolidated.document();
      assertFalse(document.isBlank());
      List.of("12.5", "***", "C-7", "O-7").forEach(value -> assertFalse(document.contains(value), value));
   }

   @Then("l'OpenAPI proposé n'a pas de paramètre « {word} » et ne contient ni le mot de passe, ni le jeton, ni la clé")
   public void noSecret(String parameter) {
      String document = consolidated.document();
      assertTrue(document.contains("paths > /orders > post > parameters[0] > name: page"), document);
      assertFalse(document.contains(parameter), document);
      List.of(PASSWORD, TOKEN, KEY).forEach(secret -> assertFalse(document.contains(secret), secret));
   }

   private InferredFieldView requestField(String path) {
      assertTrue(refusal == null, () -> "refused: " + refusal);
      return operation("POST", "/orders").fields().stream()
            .filter(field -> field.place().equals("request") && field.path().equals(path)).findFirst()
            .orElseThrow(() -> new AssertionError("no request field " + path + " in " + consolidated.operations()));
   }

   private ConsolidatedOperationView operation(String method, String path) {
      assertTrue(refusal == null, () -> "refused: " + refusal);
      return consolidated.operations().stream()
            .filter(operation -> operation.method().equals(method) && operation.path().equals(path)).findFirst()
            .orElseThrow(
                  () -> new AssertionError("no operation " + method + " " + path + " in " + consolidated.operations()));
   }

   private List<String> lines(String prefix) {
      return consolidated.document().lines().filter(line -> line.startsWith(prefix + " > ")).toList();
   }

   private static List<String> paths(String document) {
      return document.lines().filter(line -> line.startsWith("paths > "))
            .map(line -> line.split(FlatDocuments.SEPARATOR, 3)[1]).distinct().collect(Collectors.toList());
   }

   private <T> T attempt(Supplier<T> call) {
      try {
         return call.get();
      } catch (RuntimeException refused) {
         refusal = refused;
         return null;
      }
   }

   private static Call created(int index, String body) {
      return Call.post("/orders", body, "{\"id\":\"O-" + index + "\",\"status\":\"CREATED\"}");
   }

   private static Call read(String path) {
      return Call.get(path, "{\"id\":\"" + path.substring(path.lastIndexOf('/') + 1) + "\",\"items\":[]}");
   }
}
