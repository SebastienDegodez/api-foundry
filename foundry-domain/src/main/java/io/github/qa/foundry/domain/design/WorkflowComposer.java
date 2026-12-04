package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.stream.IntStream;

/**
 * Composes the Arazzo workflow of each Gherkin scenario from the contract (E3.1
 * to E3.4), pure and deterministic: at most {@value #MOST_SCENARIOS} scenarios,
 * {@value #MOST_STEPS} steps a scenario and {@value #LONGEST_STEP} characters a
 * step; each step takes the operation of the first step pattern it matches,
 * then is grounded or flagged ({@link StepGrounding}). A workflow is built only
 * when every step is grounded.
 */
public final class WorkflowComposer {
   static final int MOST_SCENARIOS = 100;
   static final int MOST_STEPS = 20;
   static final int LONGEST_STEP = 300;
   private static final int LONGEST_ID = 64;
   private static final String UNNAMED = "workflow";

   public ComposedWorkflows compose(List<Scenario> scenarios, StepPatterns patterns, WorkflowContract contract) {
      Set<String> ids = new HashSet<>();
      int[] abandoned = new int[1];
      List<ScenarioWorkflow> workflows = new ArrayList<>();
      for (Scenario scenario : scenarios.stream().limit(MOST_SCENARIOS).toList()) {
         StepGrounding grounding = new StepGrounding(contract.operations());
         List<String> steps = scenario.steps();
         IntStream.range(0, Math.min(MOST_STEPS, steps.size())).forEach(
               index -> abandoned[0] += step(grounding, new StepHeading(index + 1, steps.get(index)), patterns));
         if (steps.size() > MOST_STEPS) {
            grounding.flag(new StepHeading(MOST_STEPS + 1, steps.get(MOST_STEPS)), StepFlag.TOO_MANY_STEPS,
                  String.valueOf(steps.size()));
         }
         workflows.add(new ScenarioWorkflow(new WorkflowHeading(scenario.heading().title(), id(scenario, ids)),
               new WorkflowSteps(grounding.steps())));
      }
      return new ComposedWorkflows(workflows,
            new WorkflowOmissions(List.of(new WorkflowOmission("scenario", scenarios.size() - workflows.size()),
                  new WorkflowOmission("pattern", patterns.unread()), new WorkflowOmission("match", abandoned[0]))));
   }

   /** Grounds or flags one step; answers how many pattern matches it abandoned. */
   private static int step(StepGrounding grounding, StepHeading heading, StepPatterns patterns) {
      if (heading.text().length() > LONGEST_STEP) {
         grounding.flag(heading, StepFlag.STEP_TOO_LONG, String.valueOf(LONGEST_STEP));
         return 0;
      }
      PatternMatch match = patterns.match(heading.text());
      match.step().ifPresentOrElse(matched -> grounding.ground(heading, matched),
            () -> grounding.flag(heading, StepFlag.NO_OPERATION, ""));
      return match.abandoned();
   }

   /** The reference's name in ASCII, unique among the workflows of the request. */
   private static WorkflowId id(Scenario scenario, Set<String> ids) {
      String ascii = scenario.reference().name().toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9_]+", "-")
            .replaceAll("^-+|-+$", "");
      String base = ascii.isEmpty() ? UNNAMED : ascii.substring(0, Math.min(LONGEST_ID, ascii.length()));
      String id = IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? base : base + "-" + rank)
            .filter(candidate -> !ids.contains(candidate)).findFirst().orElseThrow();
      ids.add(id);
      return new WorkflowId(id);
   }
}
