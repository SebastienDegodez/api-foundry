package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepInputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.StepOutputView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.WorkflowStepView;
import io.github.qa.foundry.domain.design.ComposedStep;
import io.github.qa.foundry.domain.design.FlaggedStep;
import io.github.qa.foundry.domain.design.GroundedStep;
import io.github.qa.foundry.domain.design.ScenarioWorkflow;
import java.util.List;
import java.util.function.Supplier;

/**
 * A composed workflow as the published read model shows it, whether it comes
 * from a scenario or from a journey: its steps, grounded or flagged, and its
 * document when it is built.
 */
final class WorkflowViews {
   private WorkflowViews() {
   }

   static ScenarioWorkflowView view(ScenarioWorkflow workflow, String scenario, String feature,
         Supplier<String> document, String builtFrom) {
      boolean built = workflow.built();
      return new ScenarioWorkflowView(scenario, workflow.heading().title().name(), feature,
            workflow.heading().id().value(), built, built ? workflow.heading().id().file() : "",
            workflow.steps().steps().stream().map(step -> step(step, workflow)).toList(), built ? document.get() : "",
            builtFrom);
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
