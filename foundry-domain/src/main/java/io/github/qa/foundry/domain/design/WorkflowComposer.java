package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * Composes the Arazzo workflow of each Gherkin scenario from the contract (E3.1
 * to E3.4), pure and deterministic: at most {@value #MOST_SCENARIOS} scenarios,
 * {@value #MOST_STEPS} steps a scenario and {@value #LONGEST_STEP} characters a
 * step; each step takes the operation of the first step pattern it matches,
 * then is grounded or flagged ({@link StepGrounding}). A workflow is built only
 * when every step is grounded. A captured value that names no enumerated field
 * of the operation becomes no criterion and is counted {@code capture}.
 */
public final class WorkflowComposer {
   static final int MOST_SCENARIOS = 100;
   static final int MOST_STEPS = 20;
   static final int LONGEST_STEP = 300;
   private static final int LONGEST_ID = 64;
   private static final String UNNAMED = "workflow";
   private static final String MATCH = "match";
   private static final String CAPTURE = "capture";
   private static final String JOURNEY = "-journey";
   private static final String ARROW = " → ";
   private static final String TRAFFIC = "traffic";

   public ComposedWorkflows compose(List<Scenario> scenarios, StepPatterns patterns, WorkflowContract contract) {
      return compose(scenarios, patterns, new LinkedContract(contract, ProducerLinks.none()));
   }

   /**
    * The workflows of these scenarios, their links from the contract, then from
    * the other sources (E3.4).
    */
   public ComposedWorkflows compose(List<Scenario> scenarios, StepPatterns patterns, LinkedContract contract) {
      Set<String> ids = new HashSet<>();
      Map<String, Integer> omitted = new LinkedHashMap<>();
      omitted.put(MATCH, 0);
      omitted.put(CAPTURE, 0);
      List<ScenarioWorkflow> workflows = new ArrayList<>();
      for (Scenario scenario : scenarios.stream().limit(MOST_SCENARIOS).toList()) {
         StepGrounding grounding = new StepGrounding(contract);
         List<String> steps = scenario.run();
         IntStream.range(0, Math.min(MOST_STEPS, steps.size()))
               .mapToObj(index -> step(grounding, new StepHeading(index + 1, steps.get(index)), patterns))
               .flatMap(List::stream)
               .forEach(omission -> omitted.merge(omission.kind(), omission.count(), Integer::sum));
         if (steps.size() > MOST_STEPS) {
            grounding.flag(new StepHeading(MOST_STEPS + 1, steps.get(MOST_STEPS)), StepFlag.TOO_MANY_STEPS,
                  String.valueOf(steps.size()));
         }
         workflows.add(new ScenarioWorkflow(
               new WorkflowHeading(scenario.heading().title(), id(scenario.reference().name(), ids)),
               new WorkflowSteps(grounding.steps())));
      }
      return new ComposedWorkflows(workflows, new WorkflowOmissions(Stream
            .concat(
                  Stream.of(new WorkflowOmission("scenario", scenarios.size() - workflows.size()),
                        new WorkflowOmission("pattern", patterns.unread())),
                  omitted.entrySet().stream().map(entry -> new WorkflowOmission(entry.getKey(), entry.getValue())))
            .toList()));
   }

   /**
    * Grounds or flags one step; answers the pattern matches it abandoned and the
    * captured values it ignored.
    */
   private static List<WorkflowOmission> step(StepGrounding grounding, StepHeading heading, StepPatterns patterns) {
      if (heading.text().length() > LONGEST_STEP) {
         grounding.flag(heading, StepFlag.STEP_TOO_LONG, String.valueOf(LONGEST_STEP));
         return List.of();
      }
      PatternMatch match = patterns.match(heading.text());
      match.step().ifPresentOrElse(matched -> grounding.ground(heading, matched),
            () -> grounding.flag(heading, StepFlag.NO_OPERATION, ""));
      return List.of(new WorkflowOmission(MATCH, match.abandoned()),
            new WorkflowOmission(CAPTURE, match.step().map(grounding::ignored).orElse(0)));
   }

   /**
    * The workflow of each journey (E3.1): its proposed sequence grounded step by
    * step as a scenario's, each step the operation as text; its id the first
    * operation's identifier in ASCII followed by {@value #JOURNEY}, its title the
    * identifier of each step joined by {@value #ARROW}.
    */
   public List<JourneyWorkflow> compose(Journeys journeys, LinkedContract contract) {
      Set<String> ids = new HashSet<>();
      return journeys.journeys().stream().map(journey -> new JourneyWorkflow(journey, journey(journey, contract, ids)))
            .toList();
   }

   private static ScenarioWorkflow journey(Journey journey, LinkedContract contract, Set<String> ids) {
      List<OperationKey> operations = journey.proposed().steps().operations();
      StepGrounding grounding = new StepGrounding(contract);
      IntStream.range(0, Math.min(MOST_STEPS, operations.size()))
            .forEach(index -> grounding.ground(new StepHeading(index + 1, operations.get(index).value()),
                  new MatchedStep(operations.get(index), new LinkedHashMap<>())));
      if (operations.size() > MOST_STEPS) {
         grounding.flag(new StepHeading(MOST_STEPS + 1, operations.get(MOST_STEPS).value()), StepFlag.TOO_MANY_STEPS,
               String.valueOf(operations.size()));
      }
      WorkflowId id = id(identifier(contract, operations.getFirst()) + JOURNEY, ids);
      String title = operations.stream().map(operation -> identifier(contract, operation))
            .collect(Collectors.joining(ARROW));
      return new ScenarioWorkflow(
            new WorkflowHeading(new ScenarioTitle(new ScenarioReference(TRAFFIC, id.value()), title), id),
            new WorkflowSteps(grounding.steps()));
   }

   /** The operation's plain {@code operationId}, else the operation itself. */
   private static String identifier(LinkedContract contract, OperationKey operation) {
      return contract.operations().find(operation).flatMap(WorkflowOperation::identifier).filter(StepGrounding::plain)
            .orElse(operation.value());
   }

   /** A name in ASCII, unique among the workflows of the request. */
   private static WorkflowId id(String name, Set<String> ids) {
      String ascii = name.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9_]+", "-").replaceAll("^-+|-+$", "");
      String base = ascii.isEmpty() ? UNNAMED : ascii.substring(0, Math.min(LONGEST_ID, ascii.length()));
      String id = IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? base : base + "-" + rank)
            .filter(candidate -> !ids.contains(candidate)).findFirst().orElseThrow();
      ids.add(id);
      return new WorkflowId(id);
   }
}
