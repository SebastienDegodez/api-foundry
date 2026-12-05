package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Which exchanges and which declared links reach the composition (E3.4): the
 * success responses of the team space's own traffic that carry a
 * {@code Location}, the first thousand read; the links the team declares
 * between two operations of the contract.
 */
class WorkflowLinkSourcesTest {
   private static final TeamSpaceId PAYMENTS_TEAM = new TeamSpaceId("payments-team");
   private static final String CONTRACT_FILE = "order-api-1.3.yaml";
   private static final ContractDocument CONTRACT = new ContractDocument(CONTRACT_FILE, "openapi: 3.0.3");
   private static final String CREATED = "{\"id\":\"ORD-104233\",\"status\":\"CREATED\"}";
   private static final String LOCATION = "http.response.header.location";
   private static final String FEATURE = "features/order-flow.feature";

   private final CorrectionSources sources = new CorrectionSources();
   private final InMemoryContractReader contractReader = new InMemoryContractReader();
   private final ClaireFeatures features = new ClaireFeatures();
   private final ClaireMappings mappings = new ClaireMappings(PAYMENTS_TEAM);
   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final ClaireLinks links = new ClaireLinks(PAYMENTS_TEAM);
   private final PaymentsTraffic traffic = new PaymentsTraffic();
   private final ComposeScenarioWorkflowsHandler compose = new ComposeScenarioWorkflowsHandler(
         new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), contractReader),
         features, new RetrieveGherkinMappingsHandler(mappings), new PreparedWorkflowContracts(orderApi::contract),
         new FlatWorkflowDocuments(), new RetrieveTeamLinksHandler(links),
         new ListObservedExchangesHandler(traffic, traffic, traffic),
         new RetrieveDisabledAlgorithmsHandler(new InMemoryTeamFolder()));

   @BeforeEach
   void claireReadsTheCreatedOrder() {
      contractReader.prepare(CONTRACT_FILE, ContractMother.restContract("Order API",
            List.of(new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}"))));
      orderApi.operation("GET /carts/{cartId}", "getCart", 200, List.of("panier"), "");
      orderApi.operation("POST /orders", "createOrder", 201, List.of("commande-creee"), "");
      orderApi.operation("GET /orders/{orderId}", "getOrder", 200, List.of("commande-en-attente"), "");
      orderApi.body("createOrder", "commande-creee", "/id", "ORD-104233");
      orderApi.parameter("getOrder", "commande-en-attente", "orderId", "ORD-104233");
      orderApi.body("getOrder", "commande-en-attente", "/status", "CREATED");
      orderApi.enumerate("getOrder", "status", List.of("CREATED"));
      mappings.pattern("Claire crée une commande", "POST /orders");
      mappings.pattern("Claire relit la commande au statut {status}", "GET /orders/{orderId}");
      features.scenario(FEATURE, "Relire la commande créée",
            List.of("Claire crée une commande", "Claire relit la commande au statut CREATED"));
   }

   @ParameterizedTest
   @ValueSource(ints = {200, 201, 299})
   void aSuccessResponseThatCarriesALocationChainsTheNextStep(int status) {
      traffic.answered(PAYMENTS_TEAM, "POST /orders", status, 1, Map.of(LOCATION, "/orders/ORD-104233"), CREATED);

      assertEquals(List.of("POST /orders GET /orders/{orderId} 1"), deduced(composed()));
   }

   @ParameterizedTest
   @ValueSource(ints = {199, 300, 404})
   void anotherResponseOrOneWithoutLocationChainsNothing(int status) {
      traffic.answered(PAYMENTS_TEAM, "POST /orders", status, 1, Map.of(LOCATION, "/orders/ORD-104233"), CREATED);
      traffic.answered(PAYMENTS_TEAM, "POST /orders", 201, 1, Map.of(), CREATED);
      traffic.answered(new TeamSpaceId("orders-team"), "POST /orders", 201, 1, Map.of(LOCATION, "/orders/ORD-104233"),
            CREATED);

      assertEquals(List.of(), deduced(composed()));
      assertEquals("UnchainedParameter", composed().workflows().getFirst().steps().get(1).flag());
   }

   @Test
   void onlyTheMostRecentThousandLocationsAreReadWhateverCameBefore() {
      traffic.answered(PAYMENTS_TEAM, "POST /orders", 404, 1000, Map.of(LOCATION, "/orders/ORD-104233"), CREATED);
      traffic.creations(PAYMENTS_TEAM, "POST /orders", 18, "/orders/ORD-104233", CREATED);

      assertEquals(List.of("POST /orders GET /orders/{orderId} 18"), deduced(composed()));

      traffic.creations(PAYMENTS_TEAM, "POST /orders", 1000, "/orders/ORD-104233", "{\"ref\":\"ORD-104233\"}");

      assertEquals(List.of("POST /orders GET /orders/{orderId} 1000 $response.body#/ref"),
            composed().deducedLinks().stream().map(link -> link.operation() + " " + link.target() + " " + link.calls()
                  + " " + link.parameters().getFirst().expression()).toList());
   }

   @Test
   void aDeclaredLinkChainsOnlyBetweenTwoOperationsOfTheContract() {
      links.link("POST /payments", "GET /orders/{orderId}", "orderId", "$response.body#/id");
      links.link("POST /orders", "GET /orders/{id}", "orderId", "$response.body#/id");

      assertEquals("UnchainedParameter", composed().workflows().getFirst().steps().get(1).flag());

      links.link("POST /orders", "GET /orders/{orderId}", "orderId", "$response.body#/id");

      assertEquals("dictionary", composed().workflows().getFirst().steps().get(1).inputs().getFirst().origin());
   }

   @Test
   void aDeducedLinkThatNoBuiltWorkflowChainsIsNotShown() {
      traffic.creations(PAYMENTS_TEAM, "POST /orders", 3, "/carts/C-1", "{\"cart\":\"C-1\"}");
      traffic.creations(PAYMENTS_TEAM, "POST /orders", 2, "/orders/ORD-104233", CREATED);

      ScenarioWorkflows workflows = composed();

      assertEquals(List.of("POST /orders GET /orders/{orderId} 2"), deduced(workflows));
      assertEquals(List.of("201 getOrder orderId=$response.body#/id"),
            workflows
                  .deducedLinks().stream().map(link -> link.status() + " " + link.targetId() + " "
                        + link.parameters().getFirst().name() + "=" + link.parameters().getFirst().expression())
                  .toList());
   }

   private ScenarioWorkflows composed() {
      return compose.handle(new ComposeScenarioWorkflows(PAYMENTS_TEAM, CONTRACT, features.documents()));
   }

   private static List<String> deduced(ScenarioWorkflows workflows) {
      return workflows.deducedLinks().stream().map(link -> link.operation() + " " + link.target() + " " + link.calls())
            .toList();
   }
}
