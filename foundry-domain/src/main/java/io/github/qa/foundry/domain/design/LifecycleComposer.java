package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Set;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Composes one Arazzo workflow per path of each lifecycle (E3.5, E3.1 to E3.4):
 * its steps the start's operation, then each transition's, grounded as the
 * steps of a scenario ({@link StepGrounding}: links of three sources, a
 * coherent named example, the state as success criterion, nothing invented);
 * its id {@code <field>-<state>-<state>…}, free among the ids taken; its title
 * {@code <field>: <state> → <state>…}; its reference
 * {@code state-transitions#<id>}. Pure and deterministic.
 */
public final class LifecycleComposer {
   private static final String SOURCE = "state-transitions";
   private static final String SEPARATOR = "-";

   /**
    * The workflows of the paths of these lifecycles, their ids free among those
    * taken, and what was left: the lifecycles' omissions and the paths past the
    * bounds.
    */
   public ComposedWorkflows compose(Lifecycles lifecycles, LinkedContract contract, Set<String> taken) {
      WorkflowIds ids = new WorkflowIds(taken, "lifecycle");
      List<LifecyclePaths> found = lifecycles.lifecycles().stream().map(lifecycle -> lifecycle.graph().paths())
            .toList();
      List<ScenarioWorkflow> workflows = IntStream.range(0, found.size())
            .mapToObj(index -> found.get(index).paths().stream()
                  .map(path -> workflow(lifecycles.lifecycles().get(index).field(), path, contract, ids)))
            .flatMap(stream -> stream).toList();
      return new ComposedWorkflows(workflows,
            new WorkflowOmissions(
                  Stream.concat(lifecycles.omissions().omissions().stream(), Stream.of(new WorkflowOmission("path",
                        (int) found.stream().filter(paths -> paths.omission().count() > 0).count()))).toList()));
   }

   private static ScenarioWorkflow workflow(StateField field, LifecyclePath path, LinkedContract contract,
         WorkflowIds ids) {
      StepGrounding grounding = new StepGrounding(contract);
      List<MatchedStep> steps = path.steps(field);
      List<String> texts = path.texts();
      IntStream.range(0, steps.size())
            .forEach(index -> grounding.ground(new StepHeading(index + 1, texts.get(index)), steps.get(index)));
      WorkflowId id = ids.next(field.name() + SEPARATOR + String.join(SEPARATOR, path.states()));
      return new ScenarioWorkflow(new WorkflowHeading(new ScenarioTitle(new ScenarioReference(SOURCE, id.value()),
            field.name() + ": " + String.join(" → ", path.states())), id), new WorkflowSteps(grounding.steps()));
   }
}
