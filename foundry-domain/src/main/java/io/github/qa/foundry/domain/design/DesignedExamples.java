package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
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
 * given again, never designed twice.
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
      Optional<NamedExample> earlier = examples.stream().filter(example -> example.operation().equals(operation.key()))
            .map(DesignedScalars::of).filter(requirements::heldBy).findFirst();
      if (earlier.isPresent()) {
         return given(operation, earlier.get(), requirements);
      }
      Optional<Example> designed = inputs.contract().operation(operation.key())
            .flatMap(found -> design(found, unique(operation, name), requirements));
      if (designed.isEmpty()) {
         return new FlaggedStep(StepFlag.NO_EXAMPLE, operation.key().value());
      }
      NamedExample scalars = DesignedScalars.of(designed.get());
      if (!requirements.heldBy(scalars)) {
         return new FlaggedStep(StepFlag.NO_COHERENT_EXAMPLE, operation.key().value());
      }
      examples.add(designed.get());
      return given(operation, scalars, requirements);
   }

   ExampleSet examples() {
      return new ExampleSet(examples);
   }

   private Optional<Example> design(ContractOperation operation, String name, StepRequirements requirements) {
      ExampleValues values = new ExampleValues(operation.operation(), inputs.resolution().with(requirements.source()));
      return operation.specification().nominalExchange(values)
            .map(exchange -> new Example(new ExampleKey(operation.operation(), new ExampleName(name)), LABEL, exchange,
                  values.traces()));
   }

   /** The name, {@code -2}, {@code -3}… when the operation already holds it. */
   private String unique(WorkflowOperation operation, String name) {
      Set<String> taken = Stream
            .concat(operation.examples().stream().map(NamedExample::name),
                  examples.stream().filter(example -> example.operation().equals(operation.key())).map(Example::name))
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
