package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/** The steps of a workflow, in scenario order. */
public record WorkflowSteps(List<ComposedStep> steps) {
   public WorkflowSteps {
      steps = List.copyOf(steps);
   }

   /**
    * The outputs a grounded step gives the later steps, by name, in the order they
    * are first taken.
    */
   public List<LinkedOutput> outputs(StepId producer) {
      Map<String, LinkedOutput> outputs = new LinkedHashMap<>();
      steps.stream().map(ComposedStep::verdict).filter(GroundedStep.class::isInstance).map(GroundedStep.class::cast)
            .flatMap(step -> step.wiring().inputs().inputs().stream()).map(ChainedInput::output)
            .filter(output -> output.producer().equals(producer))
            .forEach(output -> outputs.putIfAbsent(output.name(), output));
      return List.copyOf(outputs.values());
   }

   /** Built when it has steps and every one is grounded. */
   public boolean built() {
      return !steps.isEmpty() && steps.stream().allMatch(step -> step.verdict() instanceof GroundedStep);
   }
}
