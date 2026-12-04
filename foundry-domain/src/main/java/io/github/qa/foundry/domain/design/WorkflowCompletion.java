package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Gives the steps of one written workflow their examples, in order (E3.8,
 * E3.4): each step on the operation it names, the values its parameters take
 * from the outputs of the earlier steps' examples, its criteria, then the first
 * named example of the contract that holds them, else a designed one.
 */
final class WorkflowCompletion {
   private static final Pattern STEP_OUTPUT = Pattern
         .compile("\\$steps\\.([A-Za-z0-9_\\-]+)\\.outputs\\.([A-Za-z0-9.\\-_]+)");
   private static final Pattern CRITERION = Pattern
         .compile("\\$response\\.body#/([A-Za-z0-9_\\-]{1,64})\\s*==\\s*'([^']{0,100})'");
   private static final String BODY = "$response.body#";

   private final StepSources sources;
   private final CompletionLog log = new CompletionLog();

   WorkflowCompletion(WorkflowOperations operations, DesignedExamples designed) {
      this.sources = new StepSources(operations, designed);
   }

   CompletedWorkflow complete(WrittenWorkflow workflow) {
      List<WrittenStep> steps = workflow.steps();
      IntStream.range(0, Math.min(WorkflowComposer.MOST_STEPS, steps.size()))
            .forEach(index -> log.add(new StepHeading(index + 1, steps.get(index).stepId()), steps.get(index),
                  outcome(workflow.workflowId(), steps.get(index))));
      if (steps.size() > WorkflowComposer.MOST_STEPS) {
         WrittenStep next = steps.get(WorkflowComposer.MOST_STEPS);
         log.add(new StepHeading(WorkflowComposer.MOST_STEPS + 1, next.stepId()), next,
               new FlaggedStep(StepFlag.TOO_MANY_STEPS, String.valueOf(steps.size())));
      }
      return new CompletedWorkflow(workflow.workflowId(), log.steps);
   }

   private StepOutcome outcome(String workflowId, WrittenStep step) {
      Optional<WorkflowOperation> found = step.call().operation().in(sources.operations());
      if (found.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_OPERATION, step.call().operation().detail());
      }
      WorkflowOperation operation = found.get();
      if (operation.success().isEmpty()) {
         return new FlaggedStep(StepFlag.NO_SUCCESS_RESPONSE, operation.key().value());
      }
      List<FieldCriterion> criteria = criteria(step.call().exchange().results().criteria());
      Optional<String> outside = criteria.stream().filter(criterion -> outside(operation, criterion))
            .map(FieldCriterion::field).findFirst();
      if (outside.isPresent()) {
         return new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, outside.get());
      }
      return choose(operation, "arazzo " + workflowId + " " + step.stepId(),
            new StepRequirements(log.propagated(step.call().exchange().parameters()), criteria));
   }

   private StepOutcome choose(WorkflowOperation operation, String name, StepRequirements requirements) {
      List<NamedExample> named = ExampleChoice.nameable(operation.examples());
      Optional<NamedExample> reused = named.stream().filter(requirements::heldBy).findFirst();
      if (reused.isPresent()) {
         return new GivenExample(new ChosenExample(operation, reused.get()),
               new ExampleProvenance(ExampleReuse.REUSED, requirements.values()));
      }
      if (!requirements.values().isEmpty() && named.stream().anyMatch(requirements::propagatedTo)) {
         return new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value());
      }
      return sources.designed().give(operation, name, requirements);
   }

   private static boolean outside(WorkflowOperation operation, FieldCriterion criterion) {
      return operation.fields().stream().filter(field -> field.name().equals(criterion.field()))
            .anyMatch(field -> !field.values().contains(criterion.value()));
   }

   private static List<FieldCriterion> criteria(List<String> conditions) {
      return conditions.stream().map(condition -> CRITERION.matcher(condition.strip())).filter(Matcher::matches)
            .map(match -> new FieldCriterion(match.group(1), match.group(2))).toList();
   }

   /** The operations of the contract and the examples designed in the request. */
   private record StepSources(WorkflowOperations operations, DesignedExamples designed) {
   }

   /**
    * The steps completed so far and, by {@code stepId}, the values the outputs of
    * their examples answer.
    */
   private static final class CompletionLog {
      private final List<CompletedStep> steps = new ArrayList<>();
      private final Map<String, SequencedMap<String, String>> outputs = new HashMap<>();

      void add(StepHeading heading, WrittenStep step, StepOutcome outcome) {
         steps.add(new CompletedStep(heading, outcome));
         if (outcome instanceof GivenExample given) {
            SequencedMap<String, String> values = new LinkedHashMap<>();
            step.call().exchange().results().outputs().entrySet().stream()
                  .filter(output -> output.getValue().startsWith(BODY))
                  .forEach(output -> Optional
                        .ofNullable(
                              given.chosen().example().scalars().body().get(output.getValue().substring(BODY.length())))
                        .ifPresent(value -> values.put(output.getKey(), value)));
            outputs.putIfAbsent(step.stepId(), values);
         }
      }

      /**
       * Each parameter written {@code $steps.<id>.outputs.<name>} whose earlier
       * step's example answers that output, with that value.
       */
      List<PropagatedValue> propagated(SequencedMap<String, String> parameters) {
         return parameters.entrySet().stream().flatMap(parameter -> {
            Matcher reference = STEP_OUTPUT.matcher(parameter.getValue().strip());
            return Optional.of(reference).filter(Matcher::matches)
                  .flatMap(matched -> Optional.ofNullable(outputs.get(matched.group(1)))
                        .map(answered -> answered.get(matched.group(2))))
                  .map(value -> new PropagatedValue(parameter.getKey(),
                        new PropagatedSource(parameter.getValue().strip(), value)))
                  .stream();
         }).toList();
      }
   }
}
