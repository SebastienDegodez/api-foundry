package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.JourneyView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.TrafficWorkflowView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.VariantView;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallMarks;
import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.CorrelatedCall;
import io.github.qa.foundry.domain.design.CorrelationHeader;
import io.github.qa.foundry.domain.design.CorrelationRule;
import io.github.qa.foundry.domain.design.JourneyFinder;
import io.github.qa.foundry.domain.design.JourneyWorkflow;
import io.github.qa.foundry.domain.design.Journeys;
import io.github.qa.foundry.domain.design.LinkedContract;
import io.github.qa.foundry.domain.design.ObservedSequence;
import io.github.qa.foundry.domain.design.TraceFallback;
import io.github.qa.foundry.domain.design.WorkflowComposer;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowDocument;
import io.github.qa.foundry.domain.design.WorkflowMark;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * Handles {@link ComposeTrafficWorkflows} (E3.1, E3.2, E3.4, §14 H9): the API
 * ownership rule first, then the correlation the person chose
 * ({@code CorrelationHeaderInvalid}), what the contract offers a workflow and
 * the {@code 2xx} exchanges the team space keeps, each read as a call and what
 * correlates it: the value of the correlation header in its request, else in
 * its response, and its trace id. The domain finds the journeys and grounds the
 * proposed sequence of each as a scenario's steps, its links from the contract,
 * the team and the {@code Location} header; the writer writes the document of
 * each built one. No value of the traffic leaves: only operations, names and
 * counts (§11 Données). Nothing is stored.
 */
public final class ComposeTrafficWorkflowsHandler {
   private static final String TRAFFIC = "traffic";

   private final ApiChangeRights rights;
   private final WorkflowContracts contracts;
   private final GeneratedDocumentWriter writer;
   private final WorkflowLinkSources links;
   private final JourneyFinder finder = new JourneyFinder();
   private final WorkflowComposer composer = new WorkflowComposer();

   public ComposeTrafficWorkflowsHandler(ApiChangeRights rights, WorkflowContracts contracts,
         GeneratedDocumentWriter writer, RetrieveTeamLinksHandler teamLinks,
         ListObservedExchangesHandler observedExchanges) {
      this.rights = rights;
      this.contracts = contracts;
      this.writer = writer;
      this.links = new WorkflowLinkSources(teamLinks, observedExchanges);
   }

   public TrafficWorkflows handle(ComposeTrafficWorkflows query) {
      rights.requireChangeOf(query.teamSpaceId(), query.contract());
      CorrelationRule rule = new CorrelationRule(CorrelationHeader.of(query.correlation().header()),
            TraceFallback.of(query.correlation().traceFallback()));
      WorkflowContract contract = contracts.read(query.contract());
      List<ObservedExchange> exchanges = links.exchanges(query.teamSpaceId());
      Journeys journeys = finder.find(contract.operations(), rule, exchanges.stream()
            .filter(exchange -> exchange.status() / 100 == 2).map(exchange -> call(exchange, rule)).toList());
      LinkedContract linked = new LinkedContract(contract,
            links.declared(query.teamSpaceId(), contract).and(links.deduced(contract, exchanges).asProducerLinks()));
      return new TrafficWorkflows(
            composer.compose(journeys, linked).stream().map(workflow -> view(workflow, rule, contract)).toList(),
            journeys.omissions().omissions().stream().map(omission -> new UnreadView(omission.kind(), omission.count()))
                  .toList());
   }

   private static CorrelatedCall call(ObservedExchange exchange, CorrelationRule rule) {
      String header = rule.header().name();
      return new CorrelatedCall(new CallTarget(exchange.method(), exchange.path()),
            new CallMarks(Optional.ofNullable(exchange.requestHeaders().get(header))
                  .or(() -> Optional.ofNullable(exchange.responseHeaders().get(header))), exchange.traceId()));
   }

   private TrafficWorkflowView view(JourneyWorkflow journey, CorrelationRule rule, WorkflowContract contract) {
      String id = journey.workflow().heading().id().value();
      return new TrafficWorkflowView(
            WorkflowViews.view(journey.workflow(), id, "",
                  () -> writer.write(WorkflowDocument
                        .of(journey.workflow(), contract.source(), WorkflowMark.journey(journey.journey(), rule))
                        .mapping()),
                  TRAFFIC),
            new JourneyView(WorkflowMark.correlation(journey.journey(), rule), journey.journey().needsReview(),
                  journey.journey().proposed().tally().sessions(), journey.journey().proposed().tally().trace(),
                  journey.journey().variants().variants().stream().map(ComposeTrafficWorkflowsHandler::variant)
                        .toList()));
   }

   private static VariantView variant(ObservedSequence sequence) {
      return new VariantView(sequence.steps().operations().stream().map(OperationKey::value).toList(),
            sequence.tally().sessions(), sequence.tally().trace());
   }
}
