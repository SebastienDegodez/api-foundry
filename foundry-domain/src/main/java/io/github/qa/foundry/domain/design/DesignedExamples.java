package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Objects;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import java.util.stream.Stream;

/**
 * The examples Foundry designs for the steps of an existing Arazzo in one
 * request (E3.8): the nominal exchange of the operation with the step's
 * propagated values and criteria set, technique {@code arazzo}, named
 * {@code arazzo <workflowId> <stepId>} ({@code -2}… when the operation already
 * holds that name). An example designed earlier that holds the same values is
 * given again, never designed twice. A design whose body answers another value
 * than a criterion asks (the contract does not accept it) is flagged
 * {@code CriterionOutsideContract}; one that does not hold the propagated
 * values, or that takes the path values of a named or kept example (Microcks
 * would not tell them apart, PRD §5: a parameter whose pattern, enumeration or
 * format admits no other value), {@code NoCoherentExample}.
 */
final class DesignedExamples {
   private static final ExampleLabel LABEL = ExampleLabel.of(Technique.ARAZZO);

   private final DesignInputs inputs;
   private final List<Example> examples = new ArrayList<>();

   DesignedExamples(RestContract contract, ValueResolution resolution) {
      this.inputs = new DesignInputs(contract, resolution);
   }

   /**
    * The example given to a step on this operation: an example designed earlier
    * that holds the requirements, else a new one, else the flag that says why none
    * can be.
    */
   StepOutcome give(WorkflowOperation operation, String name, StepRequirements requirements) {
      Optional<NamedExample> earlier = earlier(operation).map(DesignedScalars::of).filter(requirements::heldBy)
            .findFirst();
      if (earlier.isPresent()) {
         return given(operation, earlier.get(), requirements);
      }
      Optional<ContractOperation> found = inputs.contract().operation(operation.key());
      ValueResolution trial = inputs.resolution().trial();
      Optional<Example> designed = found
            .flatMap(contract -> identified(contract, unique(operation, name), requirements, trial));
      if (designed.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_EXAMPLE, operation.key().value());
      }
      NamedExample scalars = DesignedScalars.of(designed.get());
      Optional<String> refused = requirements.refusedBy(scalars);
      if (refused.isPresent()) {
         return new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, refused.get());
      }
      if (!requirements.heldBy(scalars) || dispatchedElsewhere(operation, scalars)) {
         return new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value());
      }
      inputs.resolution().adopt(trial);
      examples.add(designed.get());
      return given(operation, scalars, requirements);
   }

   /**
    * The path parameter values the named examples of each operation take, taken
    * before any design: a new example draws another ({@code ORD-0-2}) rather than
    * one Microcks would serve for a named example (PRD §5).
    */
   void reserve(WorkflowOperations operations) {
      operations.operations()
            .forEach(operation -> inputs.contract().operation(operation.key())
                  .ifPresent(contract -> operation.parameters().stream()
                        .filter(declared -> declared.place() == ParameterPlace.PATH)
                        .forEach(declared -> contract.specification().request().parameters().schema(declared.name())
                              .ifPresent(schema -> operation.examples().stream()
                                    .flatMap(example -> Optional
                                          .ofNullable(example.scalars().parameters().get(declared.name())).stream())
                                    .forEach(value -> inputs.resolution()
                                          .take(new ValueField(operation.key(), ValuePath.parameter(declared.name()),
                                                declared.name(), schema, Optional.empty()),
                                                ScenarioCell.json(schema, value)))))));
   }

   /**
    * The design; when the operation's path ends with an identifier no requirement
    * sets, nor a criterion on the body's {@code id}
    * ({@code GET /orders/{orderId}}), designed again with the value it drew,
    * origin and all, on that identifier and on the body's {@code id}, so that the
    * body answers the resource the request names. Only what the workflow writes is
    * traced to it ({@code arazzo <expression>}).
    */
   private static Optional<Example> identified(ContractOperation operation, String name, StepRequirements requirements,
         ValueResolution trial) {
      Optional<Example> first = design(operation, name, requirements, trial.trial());
      Optional<DrawnIdentifier> drawn = PropagatedValues
            .identifierOf(
                  operation.operation())
            .filter(parameter -> requirements.values().stream().noneMatch(value -> value.parameter().equals(parameter)))
            .filter(
                  parameter -> requirements.criteria().stream().noneMatch(criterion -> "id".equals(criterion.field())))
            .flatMap(parameter -> first
                  .flatMap(example -> example.values().values().stream()
                        .filter(trace -> trace.path().equals(ValuePath.parameter(parameter))).findFirst())
                  .map(trace -> new DrawnIdentifier(parameter, trace.resolved())));
      if (drawn.isEmpty()) {
         return design(operation, name, requirements, trial);
      }
      return design(operation, name, requirements, trial.with(drawn.get()));
   }

   /**
    * Whether Microcks would serve another example for the same request: one of the
    * operation, named in the contract or kept earlier, takes the same value at
    * each path parameter it dispatches on (PRD §5). A path value is drawn apart
    * from theirs, but a parameter whose pattern, enumeration or format admits no
    * other value keeps the one they took.
    */
   private boolean dispatchedElsewhere(WorkflowOperation operation, NamedExample designed) {
      List<String> keys = operation.parameters().stream().filter(declared -> declared.place() == ParameterPlace.PATH)
            .map(DeclaredParameter::name).toList();
      Stream<NamedExample> others = Stream.concat(operation.examples().stream(),
            earlier(operation).map(DesignedScalars::of));
      return !keys.isEmpty() && others.anyMatch(other -> keys.stream().allMatch(
            key -> Objects.equals(other.scalars().parameters().get(key), designed.scalars().parameters().get(key))));
   }

   private Stream<Example> earlier(WorkflowOperation operation) {
      return examples.stream().filter(example -> example.operation().equals(operation.key()));
   }

   ExampleSet examples() {
      return new ExampleSet(examples);
   }

   /**
    * The nominal exchange with the requirements set, designed with a trial
    * resolution: the path values it takes are kept only with the example.
    */
   private static Optional<Example> design(ContractOperation operation, String name, StepRequirements requirements,
         ValueResolution resolution) {
      ExampleValues values = new ExampleValues(operation.operation(), resolution.with(requirements.source()));
      return operation.specification().nominalExchange(values)
            .map(exchange -> new Example(new ExampleKey(operation.operation(), new ExampleName(name)), LABEL, exchange,
                  values.traces()));
   }

   /** The name, {@code -2}, {@code -3}… when the operation already holds it. */
   private String unique(WorkflowOperation operation, String name) {
      Set<String> taken = Stream
            .concat(operation.examples().stream().map(NamedExample::name), earlier(operation).map(Example::name))
            .collect(Collectors.toSet());
      return IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? name : name + "-" + rank)
            .filter(candidate -> !taken.contains(candidate)).findFirst().orElseThrow();
   }

   private static GivenExample given(WorkflowOperation operation, NamedExample example, StepRequirements requirements) {
      return new GivenExample(new ChosenExample(operation, example),
            new ExampleProvenance(ExampleReuse.DESIGNED, requirements.values()));
   }

   /** The contract an example is designed from and the generation's resolution. */
   private record DesignInputs(RestContract contract, ValueResolution resolution) {
   }
}
