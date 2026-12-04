package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.DeducedLinkView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.LinkParameterView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepInputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepOutputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.WorkflowStepView;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinks;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.TeamLinks.TeamLinkView;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.ComposedStep;
import io.github.qa.foundry.domain.design.ComposedWorkflows;
import io.github.qa.foundry.domain.design.ContractLink;
import io.github.qa.foundry.domain.design.DeducedLink;
import io.github.qa.foundry.domain.design.DeducedLinks;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.FlaggedStep;
import io.github.qa.foundry.domain.design.GroundedStep;
import io.github.qa.foundry.domain.design.LinkParameter;
import io.github.qa.foundry.domain.design.LinkSource;
import io.github.qa.foundry.domain.design.LinkTarget;
import io.github.qa.foundry.domain.design.LifecycleComposer;
import io.github.qa.foundry.domain.design.LinkedContract;
import io.github.qa.foundry.domain.design.LocatedAnswer;
import io.github.qa.foundry.domain.design.LocationCall;
import io.github.qa.foundry.domain.design.LocationLinks;
import io.github.qa.foundry.domain.design.ProducerLink;
import io.github.qa.foundry.domain.design.ProducerLinks;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioMappings.PatternMapping;
import io.github.qa.foundry.domain.design.ScenarioWorkflow;
import io.github.qa.foundry.domain.design.SuccessStatus;
import io.github.qa.foundry.domain.design.TracedLink;
import io.github.qa.foundry.domain.design.StepPattern;
import io.github.qa.foundry.domain.design.StepPatterns;
import io.github.qa.foundry.domain.design.StateTransitionsV1;
import io.github.qa.foundry.domain.design.WorkflowComposer;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowDocument;
import io.github.qa.foundry.domain.design.WorkflowOperation;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.net.URI;
import java.net.URISyntaxException;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * Handles {@link ComposeScenarioWorkflows} (E3.1 to E3.4): the API ownership
 * rule first, then at most {@value #MOST_FEATURES} feature files of at most
 * {@value #LONGEST_FEATURE} characters (the others, and any the Gherkin reader
 * cannot read, counted {@code feature}), the team's step patterns and what the
 * contract offers a workflow, with the links the team declares and those the
 * domain deduces from the {@code Location} headers of the team space's traffic
 * (at most {@value LocationLinks#MOST_CALLS} exchanges read); the domain
 * composes one workflow per scenario and the writer writes the document of each
 * built one. After the workflows of the scenarios, one workflow per path of
 * each lifecycle of the contract ({@code state.transitions v1}, E3.5), its
 * transitions described along the contract's and the team's links, its steps
 * grounded with the links of three sources, marked {@code state-transitions}.
 * Nothing is stored.
 */
public final class ComposeScenarioWorkflowsHandler {
   static final int MOST_FEATURES = 20;
   static final int LONGEST_FEATURE = 256 * 1024;
   private static final String LOCATION = "location";
   private static final String GHERKIN = "gherkin";
   private static final String STATE_TRANSITIONS = "state-transitions";

   private final ApiChangeRights rights;
   private final ScenarioReader scenarioReader;
   private final RetrieveGherkinMappingsHandler mappings;
   private final WorkflowContracts contracts;
   private final GeneratedDocumentWriter writer;
   private final TeamDeclaredLinks teamLinks;
   private final ListObservedExchangesHandler observedExchanges;
   private final WorkflowComposer composer = new WorkflowComposer();
   private final LocationLinks locations = new LocationLinks();
   private final StateTransitionsV1 transitions = new StateTransitionsV1();
   private final LifecycleComposer lifecycleComposer = new LifecycleComposer();

   public ComposeScenarioWorkflowsHandler(ApiChangeRights rights, ScenarioReader scenarioReader,
         RetrieveGherkinMappingsHandler mappings, WorkflowContracts contracts, GeneratedDocumentWriter writer,
         RetrieveTeamLinksHandler teamLinks, ListObservedExchangesHandler observedExchanges) {
      this.rights = rights;
      this.scenarioReader = scenarioReader;
      this.mappings = mappings;
      this.contracts = contracts;
      this.writer = writer;
      this.teamLinks = new TeamDeclaredLinks(teamLinks);
      this.observedExchanges = observedExchanges;
   }

   public ScenarioWorkflows handle(ComposeScenarioWorkflows query) {
      rights.requireChangeOf(query.teamSpaceId(), query.contract());
      List<Optional<List<Scenario>>> read = query.features().stream().limit(MOST_FEATURES).map(this::scenarios)
            .toList();
      List<Scenario> scenarios = read.stream().flatMap(Optional::stream).flatMap(List::stream).toList();
      int unreadFeatures = query.features().size() - (int) read.stream().filter(Optional::isPresent).count();
      WorkflowContract contract = contracts.read(query.contract());
      DeducedLinks deduced = locations.deduce(contract.operations(), calls(query));
      ProducerLinks declared = teamLinks.of(query.teamSpaceId(), contract);
      LinkedContract linked = new LinkedContract(contract, declared.and(deduced.asProducerLinks()));
      ComposedWorkflows composed = composer.compose(scenarios, patterns(query), linked);
      ComposedWorkflows lifecycles = lifecycleComposer.compose(
            transitions.lifecycles(new LinkedContract(contract, declared)), linked,
            composed.workflows().stream().map(workflow -> workflow.heading().id().value()).collect(Collectors.toSet()));
      List<ScenarioWorkflow> workflows = Stream.concat(composed.workflows().stream(), lifecycles.workflows().stream())
            .toList();
      return new ScenarioWorkflows(
            Stream.concat(composed.workflows().stream().map(workflow -> view(workflow, contract, GHERKIN)),
                  lifecycles.workflows().stream().map(workflow -> view(workflow, contract, STATE_TRANSITIONS)))
                  .toList(),
            Stream.of(Stream.of(new UnreadView("feature", unreadFeatures)),
                  composed.omissions().omissions().stream()
                        .map(omission -> new UnreadView(omission.kind(), omission.count())),
                  lifecycles.omissions().omissions().stream()
                        .map(omission -> new UnreadView(omission.kind(), omission.count())))
                  .flatMap(unread -> unread).filter(unread -> unread.count() > 0).toList(),
            deduced.chainedIn(workflows).stream().map(link -> view(link, contract)).toList());
   }

   /**
    * The exchanges of the team space whose success response carries a
    * {@code Location} on the host it reached, the most recent
    * {@value LocationLinks#MOST_CALLS}, oldest first.
    */
   private List<LocationCall> calls(ComposeScenarioWorkflows query) {
      Deque<LocationCall> recent = new ArrayDeque<>();
      observedExchanges.handle(new ListObservedExchanges(query.teamSpaceId())).stream()
            .filter(exchange -> exchange.status() / 100 == 2).flatMap(exchange -> located(exchange).stream())
            .forEach(call -> {
               recent.addLast(call);
               if (recent.size() > LocationLinks.MOST_CALLS) {
                  recent.removeFirst();
               }
            });
      return List.copyOf(recent);
   }

   private static Optional<LocationCall> located(ObservedExchange exchange) {
      return Optional.ofNullable(exchange.responseHeaders().get(LOCATION))
            .filter(location -> onItsHost(location, exchange.host()))
            .map(location -> new LocationCall(new CallTarget(exchange.method(), exchange.path()),
                  new LocatedAnswer(location, exchange.responseBody().orElse(""))));
   }

   /**
    * Whether a {@code Location} names a resource of the host the exchange reached:
    * a path ({@code /orders/ORD-1}, never {@code //other/…}), or an absolute URL
    * whose host is that one, known; another API's resource never links two
    * operations of this contract.
    */
   static boolean onItsHost(String location, Optional<String> host) {
      String written = location.strip();
      if (written.startsWith("/")) {
         return !written.startsWith("//");
      }
      try {
         String named = new URI(written).getHost();
         return named != null && host.map(reached -> reached.split(":", 2)[0])
               .filter(reached -> reached.equalsIgnoreCase(named)).isPresent();
      } catch (URISyntaxException unreadable) {
         return false;
      }
   }

   private static DeducedLinkView view(DeducedLink deduced, WorkflowContract contract) {
      ContractLink link = deduced.link().link().link();
      OperationKey producer = deduced.link().operation();
      return new DeducedLinkView(producer.value(),
            contract.operations().operations().stream().filter(operation -> operation.key().equals(producer))
                  .findFirst().flatMap(operation -> operation.facts().behaviour().answer().success())
                  .map(SuccessStatus::code).map(String::valueOf).orElse(""),
            link.target().operation().map(OperationKey::value).orElse(""), link.target().identifier().orElse(""),
            link.parameters().stream().map(parameter -> new LinkParameterView(parameter.name(), parameter.expression()))
                  .toList(),
            deduced.calls());
   }

   private Optional<List<Scenario>> scenarios(FeatureDocument feature) {
      if (feature.content().length() > LONGEST_FEATURE) {
         return Optional.empty();
      }
      try {
         return Optional.of(scenarioReader.read(feature));
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private StepPatterns patterns(ComposeScenarioWorkflows query) {
      return StepPatterns.of(mappings.handle(new RetrieveGherkinMappings(query.teamSpaceId())).patterns().stream()
            .filter(mapping -> mapping.source() != null && !mapping.source().isBlank() && mapping.operation() != null)
            .map(mapping -> new PatternMapping(new StepPattern(mapping.source()), mapping.operation())).toList());
   }

   private ScenarioWorkflowView view(ScenarioWorkflow workflow, WorkflowContract contract, String builtFrom) {
      boolean built = workflow.built();
      return new ScenarioWorkflowView(workflow.heading().title().reference().text(), workflow.heading().title().name(),
            workflow.heading().title().reference().feature(), workflow.heading().id().value(), built,
            built ? workflow.heading().id().file() : "",
            workflow.steps().steps().stream().map(step -> step(step, workflow)).toList(),
            built ? writer.write(WorkflowDocument.of(workflow, contract.source()).mapping()) : "", builtFrom);
   }

   private static WorkflowStepView step(ComposedStep step, ScenarioWorkflow workflow) {
      int position = step.heading().position();
      String text = step.heading().text();
      return switch (step.verdict()) {
         case GroundedStep grounded -> new WorkflowStepView(position, text, grounded.call().id().value(),
               grounded.call().example().operation().key().value(), grounded.call().example().example().name(),
               grounded.wiring().inputs().inputs().stream()
                     .map(input -> new StepInputView(input.parameter().name(), input.parameter().place().code(),
                           input.output().producer().value(), input.output().name(), input.output().origin().code()))
                     .toList(),
               workflow.steps().outputs(grounded.call().id()).stream()
                     .map(output -> new StepOutputView(output.name(), output.expression(), output.origin().code()))
                     .toList(),
               grounded.wiring().criteria().conditions(), "", "");
         case FlaggedStep flagged -> new WorkflowStepView(position, text, "", "", "", List.of(), List.of(), List.of(),
               flagged.flag().code(), flagged.detail());
      };
   }
}
