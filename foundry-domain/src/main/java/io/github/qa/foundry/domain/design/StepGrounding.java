package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;
import java.util.stream.IntStream;

/**
 * Grounds the steps of one scenario in the contract, in order (E3.2 to E3.4):
 * each matched step's operation and success status, its criteria, the inputs
 * the links of the closest earlier grounded steps feed (the contract's, then
 * the team's, then those deduced from traffic), then its example.
 */
final class StepGrounding {
   private static final Pattern PLAIN = Pattern.compile("[A-Za-z0-9_\\-]{1,64}");
   private static final Pattern OUTPUT_NAME = Pattern.compile("[a-zA-Z0-9.\\-_]{1,64}");
   private static final List<String> EXPRESSIONS = List.of("$response.body#", "$response.header.");

   private final LinkedContract contract;
   private final List<ComposedStep> steps = new ArrayList<>();

   StepGrounding(LinkedContract contract) {
      this.contract = contract;
   }

   void flag(StepHeading heading, StepFlag flag, String detail) {
      steps.add(new ComposedStep(heading, new FlaggedStep(flag, detail)));
   }

   void ground(StepHeading heading, MatchedStep matched) {
      steps.add(new ComposedStep(heading, verdict(heading, matched)));
   }

   /**
    * How many values the step captured that name no enumerated field of its
    * operation (an outline {@code <placeholder>} among them): they become no
    * criterion.
    */
   int ignored(MatchedStep matched) {
      return contract.operations().find(matched.operation())
            .map(operation -> (int) matched.captures().keySet().stream()
                  .filter(name -> operation.fields().stream().map(EnumeratedField::name).noneMatch(name::equals))
                  .count())
            .orElse(0);
   }

   List<ComposedStep> steps() {
      return List.copyOf(steps);
   }

   private StepVerdict verdict(StepHeading heading, MatchedStep matched) {
      Optional<WorkflowOperation> found = contract.operations().find(matched.operation());
      if (found.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_OPERATION, matched.operation().value());
      }
      WorkflowOperation operation = found.get();
      if (operation.success().isEmpty()) {
         return new FlaggedStep(StepFlag.NO_SUCCESS_RESPONSE, operation.key().value());
      }
      Optional<String> outside = outside(operation, matched.captures());
      if (outside.isPresent()) {
         return new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, outside.get());
      }
      List<ChainedInput> inputs = new ArrayList<>();
      for (DeclaredParameter parameter : operation.parameters()) {
         Optional<LinkedOutput> output = producer(operation, parameter);
         output.ifPresent(linked -> inputs.add(new ChainedInput(parameter, linked)));
         if (output.isEmpty() && parameter.place() == ParameterPlace.PATH) {
            return new FlaggedStep(StepFlag.UNCHAINED_PARAMETER, parameter.name());
         }
      }
      return example(heading, operation, new StepWiring(new ChainedInputs(inputs),
            new StepCriteria(operation.success().get(), criteria(operation, matched.captures()))));
   }

   private StepVerdict example(StepHeading heading, WorkflowOperation operation, StepWiring wiring) {
      List<NamedExample> candidates = ExampleChoice.nameable(operation.examples());
      if (candidates.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_EXAMPLE, operation.key().value());
      }
      return ExampleChoice
            .coherent(candidates, wiring.criteria().fields(), wiring.inputs().inputs(), this::chosenExample)
            .<StepVerdict>map(chosen -> new GroundedStep(
                  new StepCall(stepId(heading, operation), new ChosenExample(operation, chosen)), wiring))
            .orElse(new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value()));
   }

   private static Optional<String> outside(WorkflowOperation operation, SequencedMap<String, String> captures) {
      return operation.fields().stream().filter(field -> captures.containsKey(field.name()))
            .filter(field -> !allowed(field, captures.get(field.name()))).map(EnumeratedField::name).findFirst();
   }

   private static List<FieldCriterion> criteria(WorkflowOperation operation, SequencedMap<String, String> captures) {
      return operation.fields().stream().filter(field -> captures.containsKey(field.name()))
            .map(field -> new FieldCriterion(field.name(), captures.get(field.name()))).toList();
   }

   private static boolean allowed(EnumeratedField field, String value) {
      return PLAIN.matcher(field.name()).matches() && field.values().contains(value) && SafeName.writable(value);
   }

   private Optional<LinkedOutput> producer(WorkflowOperation operation, DeclaredParameter parameter) {
      return IntStream.iterate(steps.size() - 1, index -> index >= 0, index -> index - 1).mapToObj(steps::get)
            .flatMap(step -> grounded(step).stream())
            .flatMap(producer -> contract.links(producer.call().example().operation())
                  .filter(traced -> operation.targetedBy(traced.link()))
                  .flatMap(traced -> traced.link().parameters().stream()
                        .map(link -> new LinkedOutput(new OutputSource(producer.call().id(), traced.origin()), link))))
            .filter(output -> feeds(output, parameter)).filter(this::free).findFirst();
   }

   private static boolean feeds(LinkedOutput output, DeclaredParameter parameter) {
      String written = output.link().name();
      boolean located = !written.contains(".") || written.equals(parameter.place().code() + "." + parameter.name());
      return located && output.name().equals(parameter.name()) && OUTPUT_NAME.matcher(output.name()).matches()
            && EXPRESSIONS.stream().anyMatch(output.expression()::startsWith) && SafeName.writable(output.expression());
   }

   /**
    * No later step already takes an output of that name with another expression.
    */
   private boolean free(LinkedOutput output) {
      return steps.stream().flatMap(step -> grounded(step).stream())
            .flatMap(step -> step.wiring().inputs().inputs().stream()).map(ChainedInput::output)
            .filter(taken -> taken.producer().equals(output.producer()) && taken.name().equals(output.name()))
            .allMatch(taken -> taken.expression().equals(output.expression()));
   }

   private Optional<NamedExample> chosenExample(StepId id) {
      return steps.stream().flatMap(step -> grounded(step).stream()).filter(step -> step.call().id().equals(id))
            .map(step -> step.call().example().example()).findFirst();
   }

   /**
    * An identifier Arazzo takes as it is: letters, digits, {@code _} and
    * {@code -}.
    */
   static boolean plain(String identifier) {
      return PLAIN.matcher(identifier).matches();
   }

   private StepId stepId(StepHeading heading, WorkflowOperation operation) {
      String base = operation.identifier().filter(StepGrounding::plain).orElse("step-" + heading.position());
      List<String> taken = steps.stream().flatMap(step -> grounded(step).stream()).map(step -> step.call().id().value())
            .toList();
      return new StepId(IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? base : base + "-" + rank)
            .filter(id -> !taken.contains(id)).findFirst().orElseThrow());
   }

   private static Optional<GroundedStep> grounded(ComposedStep step) {
      return Optional.of(step.verdict()).filter(GroundedStep.class::isInstance).map(GroundedStep.class::cast);
   }
}
