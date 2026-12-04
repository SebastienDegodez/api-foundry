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
 * values, or that Microcks would not tell apart from another example of the
 * operation, {@code NoCoherentExample}.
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
      Optional<NamedExample> trial = found
            .flatMap(contract -> design(contract, name, requirements, inputs.resolution().renewed()))
            .map(DesignedScalars::of);
      if (trial.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_EXAMPLE, operation.key().value());
      }
      Optional<String> refused = requirements.refusedBy(trial.get());
      if (refused.isPresent()) {
         return new FlaggedStep(StepFlag.CRITERION_OUTSIDE_CONTRACT, refused.get());
      }
      if (!requirements.heldBy(trial.get()) || dispatchedElsewhere(operation, trial.get(), operation.examples())) {
         return new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value());
      }
      Optional<Example> designed = found
            .flatMap(contract -> design(contract, unique(operation, name), requirements, inputs.resolution()));
      NamedExample scalars = designed.map(DesignedScalars::of).orElse(trial.get());
      if (designed.isEmpty() || !requirements.heldBy(scalars) || dispatchedElsewhere(operation, scalars,
            Stream.concat(operation.examples().stream(), earlier(operation).map(DesignedScalars::of)).toList())) {
         return new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value());
      }
      examples.add(designed.get());
      return given(operation, scalars, requirements);
   }

   /**
    * Whether Microcks would serve another of these examples for the same request:
    * one takes the same value at each path parameter it dispatches on (PRD §5).
    * The examples a trial design is held against are the contract's; the example
    * kept is held against those designed earlier too.
    */
   private static boolean dispatchedElsewhere(WorkflowOperation operation, NamedExample designed,
         List<NamedExample> others) {
      List<String> keys = operation.parameters().stream().filter(declared -> declared.place() == ParameterPlace.PATH)
            .map(DeclaredParameter::name).toList();
      return !keys.isEmpty() && others.stream().anyMatch(other -> keys.stream().allMatch(
            key -> Objects.equals(other.scalars().parameters().get(key), designed.scalars().parameters().get(key))));
   }

   private Stream<Example> earlier(WorkflowOperation operation) {
      return examples.stream().filter(example -> example.operation().equals(operation.key()));
   }

   ExampleSet examples() {
      return new ExampleSet(examples);
   }

   /**
    * The nominal exchange with the requirements set. A trial is designed with a
    * renewed resolution, so that a design that is not kept takes no path value
    * from the ones kept.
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
