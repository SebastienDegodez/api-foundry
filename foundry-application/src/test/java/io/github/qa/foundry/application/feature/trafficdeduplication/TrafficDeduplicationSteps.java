package io.github.qa.foundry.application.feature.trafficdeduplication;

import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.teamcontext.TrafficMappings;
import io.github.qa.foundry.application.feature.SeededDrawSource;
import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.cucumber.datatable.DataTable;
import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamples;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.design.query.ApiTrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryProposalRepository;
import io.github.qa.foundry.application.feature.trafficreception.InMemoryContracts;
import io.github.qa.foundry.application.feature.trafficreception.NoPathDecisions;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.query.ProposalReview;
import io.github.qa.foundry.application.proposal.query.RetrieveProposal;
import io.github.qa.foundry.application.proposal.query.RetrieveProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.proposal.ItemNote;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Collectors;

/**
 * Bindings of traffic-deduplication.feature: the scenarios enter through Test
 * design's {@code ProposeTrafficExamples}, which reads the candidates of
 * {@code ListTrafficCandidates}, and read the proposal back through
 * {@code RetrieveProposal}, wired as the composition root wires them; the
 * exchanges come from Traffic observation's {@code ListObservedExchanges} over
 * an in-memory log ({@link InMemoryObservedCalls}), the contracts from an
 * in-memory Microcks ({@link InMemoryContracts}). Scenario names start with
 * their number (S1_, S2_) so that {@code -Dcucumber.filter.name="^S1_"} runs
 * one scenario.
 */
public class TrafficDeduplicationSteps {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final ApiIdentity API_PASTRY = ApiIdentity.of("API Pastry", "2.0");
   private static final MediaType JSON = new MediaType("application/json");
   private static final String OUTSIDE_CONTRACT = "OutsideContract";

   private final InMemoryObservedCalls traffic = new InMemoryObservedCalls();
   private final InMemoryContracts contracts = new InMemoryContracts();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final InMemoryProposalRepository proposals = new InMemoryProposalRepository();
   private final TrafficCandidates trafficCandidates = new TrafficCandidates(
         new TrafficFlows(
               new ListTeamContractsHandler(new ApiOwnership(contracts, new IdentifyRepositoryOwnerHandler(contracts)),
                     contracts, new RetrieveDeclaredContractFilesHandler(contracts),
                     new RepositoryDeclaration(contracts), contracts, contracts),
               contractReader, contracts, new RetrieveTrafficMappingsHandler(teamSpace -> TrafficMappings.none())),
         new ListObservedExchangesHandler(traffic, traffic, traffic), new NoPathDecisions());
   private final ProposeTrafficExamplesHandler proposeTrafficExamples = new ProposeTrafficExamplesHandler(
         trafficCandidates, (api, examples) -> api.displayName(), new SubmitProposalHandler(proposals::save),
         new RetrieveGenerationSettingsHandler(new InMemoryTeamFolder()), new SeededDrawSource());
   private final RetrieveProposalHandler retrieveProposal = new RetrieveProposalHandler(proposals);

   private ProposalReview proposal;
   private ApiTrafficCandidates candidates;

   @Given("API Pastry 2.0, commune, dont « GET \\/pastry\\/\\{name} » répond 200 une pâtisserie de taille S, M ou L, ou 404, et « POST \\/order » crée une commande, 201 ou 400")
   public void apiPastryWithItsSizes() {
      ContractDocument document = new ContractDocument("API Pastry-2.0.yaml", "contrat API Pastry 2.0 de Microcks");
      contracts.importApi(API_PASTRY, document);
      contractReader.prepare(document.name(), pastryContract());
   }

   @Given("payments-team a observé ces appels :")
   public void paymentsTeamObservedTheseCalls(DataTable calls) {
      calls.asMaps()
            .forEach(call -> traffic.receive(PAYMENTS_TEAM, Integer.parseInt(call.get("appels")), call.get("requête"),
                  Integer.parseInt(call.get("statut")), text(call.get("corps de requête")),
                  text(call.get("corps de réponse"))));
   }

   @When("Claire demande les exemples d'API Pastry 2.0 depuis le trafic")
   public void claireAsksForTheExamplesFromTraffic() {
      candidates = trafficCandidates.of(PAYMENTS_TEAM).apis().stream()
            .filter(candidate -> candidate.api().equals(API_PASTRY)).findFirst().orElseThrow();
      proposeTrafficExamples.handle(new ProposeTrafficExamples("traffic-api-pastry", PAYMENTS_TEAM, API_PASTRY));
      proposal = retrieveProposal.handle(new RetrieveProposal(new ProposalId("traffic-api-pastry"), PAYMENTS_TEAM));
   }

   @Then("{int} candidats sont proposés :")
   public void theseCandidatesAreProposed(int count, DataTable expected) {
      Map<String, String> statuses = candidates.examples().stream().collect(Collectors.toMap(
            example -> example.operation().value() + " " + example.name(), example -> example.response().status()));
      List<List<String>> proposed = proposal.items().stream().map(item -> {
         String key = item.key().operation().value() + " " + item.key().itemName().value();
         return List.of(item.key().operation().value(), item.key().itemName().value(),
               item.representedCalls().map(calls -> String.valueOf(calls.count())).orElse("aucun"),
               statuses.getOrDefault(key, "aucun"), outsideContract(item.notes()));
      }).toList();
      assertEquals(expected.asLists().subList(1, expected.height()).stream()
            .map(row -> row.stream().map(TrafficDeduplicationSteps::text).toList()).toList(), proposed);
      assertEquals(count, proposed.size());
   }

   @Then("chaque candidat cite l'algorithme « {word} {word} »")
   public void eachCandidateCitesTheAlgorithm(String algorithm, String version) {
      AlgorithmRef cited = new AlgorithmRef(algorithm, Integer.parseInt(version.substring(1)));
      assertEquals(List.of(Optional.of(cited)),
            proposal.items().stream().map(ProposalReview.Item::algorithm).distinct().toList());
      assertEquals(List.of(Optional.of(cited)),
            candidates.examples().stream().map(Example::algorithm).distinct().toList());
   }

   private static String outsideContract(List<ItemNote> notes) {
      return notes.stream().filter(note -> OUTSIDE_CONTRACT.equals(note.reason())).map(ItemNote::path)
            .collect(Collectors.joining(", "));
   }

   private static String text(String cell) {
      return cell == null ? "" : cell.strip();
   }

   /**
    * API Pastry 2.0 as the scenarios read it: a pastry has a name, a size among S,
    * M and L and a price; reading an unknown one answers 404; an order names a
    * pastry and a quantity, 201 or 400.
    */
   private static RestContract pastryContract() {
      SchemaSpec text = scalar("string", EnumeratedValues.none());
      SchemaSpec pastry = object(Map.of("name", text, "size",
            scalar("string", new EnumeratedValues(List.of(quoted("S"), quoted("M"), quoted("L")))), "price",
            scalar("number", EnumeratedValues.none())), List.of("name", "size", "price"));
      SchemaSpec order = object(Map.of("pastry", text, "quantity", scalar("integer", EnumeratedValues.none())),
            List.of("pastry", "quantity"));
      SequencedMap<String, SchemaSpec> name = new LinkedHashMap<>();
      name.put("name", text);
      ContractOperation read = new ContractOperation(new OperationKey("GET /pastry/{name}"),
            new OperationSpec(new RequestSpec(new ParameterSpecs(name), Optional.empty()),
                  new ResponseSpecs(List.of(json("200", pastry), new ResponseSpec("404", Optional.empty())))));
      ContractOperation create = new ContractOperation(new OperationKey("POST /order"),
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.of(order)),
                  new ResponseSpecs(List.of(json("201", order), new ResponseSpec("400", Optional.empty())))));
      return new RestContract(API_PASTRY,
            new ContractPaths(new ContractOperations(List.of(read, create)), new UnresolvedReferences(List.of())));
   }

   private static ResponseSpec json(String status, SchemaSpec schema) {
      return new ResponseSpec(status,
            Optional.of(new DeclaredContent(JSON, new BodySpec(Optional.of(schema), DeclaredExamples.none()))));
   }

   private static SchemaSpec scalar(String type, EnumeratedValues values) {
      return new SchemaSpec(new DeclaredValues(Optional.empty(), values),
            new SchemaStructure(SchemaType.of(type), SchemaMembers.none()));
   }

   private static SchemaSpec object(Map<String, SchemaSpec> properties, List<String> required) {
      SequencedMap<String, SchemaSpec> byName = new LinkedHashMap<>();
      required.forEach(property -> byName.put(property, properties.get(property)));
      return new SchemaSpec(DeclaredValues.none(), new SchemaStructure(SchemaType.of("object"),
            new SchemaMembers(new Properties(byName, required), Optional.empty())));
   }

   private static ExampleValue quoted(String text) {
      return new ExampleValue("\"" + text + "\"");
   }
}
