package io.github.qa.foundry.application.feature.trafficworkflows;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflows;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.api.CorrelationView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows;
import io.github.qa.foundry.application.feature.contractcorrection.CorrectionSources;
import io.github.qa.foundry.application.feature.deliverypreview.ScriptedDeliveryChecks;
import io.github.qa.foundry.application.feature.nominalexamples.ContractMother;
import io.github.qa.foundry.application.feature.nominalexamples.InMemoryContractReader;
import io.github.qa.foundry.application.feature.scenarioworkflows.ClaireLinks;
import io.github.qa.foundry.application.feature.scenarioworkflows.FlatWorkflowDocuments;
import io.github.qa.foundry.application.feature.scenarioworkflows.OrderApiWorkflowContract;
import io.github.qa.foundry.application.feature.scenarioworkflows.PreparedWorkflowContracts;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflow;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowOutdated;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.CorrelationHeaderInvalid;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.BodyAttributes;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import io.github.qa.foundry.domain.traffic.Span;
import io.github.qa.foundry.domain.traffic.SpanAttributes;
import io.github.qa.foundry.domain.traffic.SpanKind;
import io.github.qa.foundry.domain.traffic.Spans;
import java.time.Instant;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The edges of the workflows from traffic that the scenarios leave open
 * (branch_unreachable_via_AC): a header the response carries, a failed call, a
 * call nothing correlates, the header's name refused, a download no preview
 * gave. The contract and the doubles are those of traffic-workflows.feature.
 */
class TrafficWorkflowEdgesTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");
   private static final ContractDocument CONTRACT = new ContractDocument("order-api-1.3.yaml", "openapi: 3.0.3");

   private final CorrelatedTraffic traffic = new CorrelatedTraffic();
   private final OrderApiWorkflowContract orderApi = new OrderApiWorkflowContract();
   private final ComposeTrafficWorkflowsHandler compose;

   TrafficWorkflowEdgesTest() {
      CorrectionSources sources = new CorrectionSources();
      InMemoryContractReader reader = new InMemoryContractReader();
      reader.prepare(CONTRACT.name(),
            ContractMother.restContract("Order API", List.of(new OperationKey("POST /orders"))));
      orderApi.operation("POST /orders", "createOrder", 201, List.of("commande-creee"),
            "getOrder orderId=$response.body#/id");
      orderApi.operation("GET /orders/{orderId}", "getOrder", 200, List.of("commande-relue"), "");
      compose = new ComposeTrafficWorkflowsHandler(
            new ApiChangeRights(new ApiOwnership(sources, new IdentifyRepositoryOwnerHandler(sources)), reader),
            new PreparedWorkflowContracts(orderApi::contract), new FlatWorkflowDocuments(),
            new RetrieveTeamLinksHandler(new ClaireLinks(TEAM)),
            new ListObservedExchangesHandler(traffic, traffic, traffic));
   }

   @Test
   void aHeaderTheResponseCarriesCorrelatesAndAFailedCallIsNoStep() {
      export(call("GET", "/orders/A", 500, "http.request.header.x-correlation-id", "j-1"),
            call("POST", "/orders", 201, "http.response.header.x-correlation-id", "j-1"),
            call("GET", "/orders/A", 200, "http.response.header.x-correlation-id", "j-1"));

      TrafficWorkflows workflows = build(new CorrelationView("", false));

      assertEquals(List.of("POST /orders", "GET /orders/{orderId}"),
            workflows.workflows().getFirst().workflow().steps().stream().map(step -> step.operation()).toList());
      assertEquals("x-correlation-id", workflows.workflows().getFirst().journey().correlation());
   }

   @Test
   void theCallsNothingCorrelatesAreCountedAndAnInvalidHeaderIsRefused() {
      export(call("POST", "/orders", 201, "http.request.header.x-other", "j-1"),
            call("GET", "/orders/A", 200, "http.request.header.x-other", "j-1"));

      assertEquals(List.of(new UnreadView("uncorrelated", 2)), build(new CorrelationView("", false)).unread());
      assertThrows(CorrelationHeaderInvalid.class, () -> build(new CorrelationView("x correlation", true)));
   }

   @Test
   void aDownloadOfAWorkflowNoPreviewGaveIsOutdated() {
      DownloadTrafficWorkflowHandler download = new DownloadTrafficWorkflowHandler(compose,
            new ScriptedDeliveryChecks());

      assertThrows(ScenarioWorkflowOutdated.class, () -> download.handle(new DownloadTrafficWorkflow(TEAM, CONTRACT,
            new CorrelationView("", true), "createorder-journey", "0".repeat(64))));
   }

   private TrafficWorkflows build(CorrelationView correlation) {
      return compose.handle(new ComposeTrafficWorkflows(TEAM, CONTRACT, correlation));
   }

   private void export(Span... spans) {
      traffic.append(TEAM, new ReceivedTraffic(Instant.parse("2026-12-04T09:00:00Z"),
            new Spans(List.of(spans)).receive(BodyAttributes.standard())));
   }

   private static Span call(String method, String path, int status, String header, String value) {
      Map<String, String> attributes = new HashMap<>(
            Map.of("http.request.method", method, "url.path", path, "http.response.status_code", String.valueOf(status),
                  "http.response.body.content", "{\"id\":\"A\"}", header, value));
      attributes.put(SpanAttributes.TRACE, "%032x".formatted(path.length() + status));
      return new Span(SpanKind.SERVER, new SpanAttributes(attributes));
   }
}
