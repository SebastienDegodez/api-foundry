package io.github.qa.foundry.application.design.api;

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
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ComposedStep;
import io.github.qa.foundry.domain.design.ComposedWorkflows;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.FlaggedStep;
import io.github.qa.foundry.domain.design.GroundedStep;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioMappings.PatternMapping;
import io.github.qa.foundry.domain.design.ScenarioWorkflow;
import io.github.qa.foundry.domain.design.StepPattern;
import io.github.qa.foundry.domain.design.StepPatterns;
import io.github.qa.foundry.domain.design.WorkflowComposer;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowDocument;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link ComposeScenarioWorkflows} (E3.1 to E3.4): the API ownership
 * rule first, then at most {@value #MOST_FEATURES} feature files of at most
 * {@value #LONGEST_FEATURE} characters (the others, and any the Gherkin reader
 * cannot read, counted {@code feature}), the team's step patterns and what the
 * contract offers a workflow; the domain composes one workflow per scenario and
 * the writer writes the document of each built one. Nothing is stored.
 */
public final class ComposeScenarioWorkflowsHandler {
   static final int MOST_FEATURES = 20;
   static final int LONGEST_FEATURE = 256 * 1024;

   private final ApiChangeRights rights;
   private final ScenarioReader scenarioReader;
   private final RetrieveGherkinMappingsHandler mappings;
   private final WorkflowContracts contracts;
   private final GeneratedDocumentWriter writer;
   private final RetrieveTeamLinksHandler teamLinks;
   private final ListObservedExchangesHandler observedExchanges;
   private final WorkflowComposer composer = new WorkflowComposer();

   public ComposeScenarioWorkflowsHandler(ApiChangeRights rights, ScenarioReader scenarioReader,
         RetrieveGherkinMappingsHandler mappings, WorkflowContracts contracts, GeneratedDocumentWriter writer,
         RetrieveTeamLinksHandler teamLinks, ListObservedExchangesHandler observedExchanges) {
      this.rights = rights;
      this.scenarioReader = scenarioReader;
      this.mappings = mappings;
      this.contracts = contracts;
      this.writer = writer;
      this.teamLinks = teamLinks;
      this.observedExchanges = observedExchanges;
   }

   public ScenarioWorkflows handle(ComposeScenarioWorkflows query) {
      rights.requireChangeOf(query.teamSpaceId(), query.contract());
      List<Optional<List<Scenario>>> read = query.features().stream().limit(MOST_FEATURES).map(this::scenarios)
            .toList();
      List<Scenario> scenarios = read.stream().flatMap(Optional::stream).flatMap(List::stream).toList();
      int unreadFeatures = query.features().size() - (int) read.stream().filter(Optional::isPresent).count();
      WorkflowContract contract = contracts.read(query.contract());
      ComposedWorkflows composed = composer.compose(scenarios, patterns(query), contract);
      return new ScenarioWorkflows(
            composed.workflows().stream().map(workflow -> view(workflow, contract)).toList(), Stream
                  .concat(Stream.of(new UnreadView("feature", unreadFeatures)),
                        composed.omissions().omissions().stream()
                              .map(omission -> new UnreadView(omission.kind(), omission.count())))
                  .filter(unread -> unread.count() > 0).toList(),
            List.of());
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

   private ScenarioWorkflowView view(ScenarioWorkflow workflow, WorkflowContract contract) {
      boolean built = workflow.built();
      return new ScenarioWorkflowView(workflow.heading().title().reference().text(), workflow.heading().title().name(),
            workflow.heading().title().reference().feature(), workflow.heading().id().value(), built,
            built ? workflow.heading().id().file() : "",
            workflow.steps().steps().stream().map(step -> step(step, workflow)).toList(),
            built ? writer.write(WorkflowDocument.of(workflow, contract.source()).mapping()) : "");
   }

   private static WorkflowStepView step(ComposedStep step, ScenarioWorkflow workflow) {
      int position = step.heading().position();
      String text = step.heading().text();
      return switch (step.verdict()) {
         case GroundedStep grounded -> new WorkflowStepView(position, text, grounded.call().id().value(),
               grounded.call().example().operation().key().value(), grounded.call().example().example().name(),
               grounded.wiring().inputs().inputs().stream()
                     .map(input -> new StepInputView(input.parameter().name(), input.parameter().place().code(),
                           input.output().producer().value(), input.output().name(), ""))
                     .toList(),
               workflow.steps().outputs(grounded.call().id()).stream()
                     .map(output -> new StepOutputView(output.name(), output.expression(), "")).toList(),
               grounded.wiring().criteria().conditions(), "", "");
         case FlaggedStep flagged -> new WorkflowStepView(position, text, "", "", "", List.of(), List.of(), List.of(),
               flagged.flag().code(), flagged.detail());
      };
   }
}
