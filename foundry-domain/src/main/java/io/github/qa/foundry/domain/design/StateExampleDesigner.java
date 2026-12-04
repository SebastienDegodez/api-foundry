package io.github.qa.foundry.domain.design;

/**
 * Designs the examples of the technique {@code state-transitions} (E3.5, §8
 * {@code state.transitions v1}): for an operation that reads a resource, one
 * example per state its success body enumerates ({@link ContractOperation}).
 * Any other operation gets no example and no coverage gap: the technique
 * designs states, not the values of a field.
 */
public record StateExampleDesigner() implements ExampleTechnique {
   private static final ExampleLabel LABEL = ExampleLabel.of(Technique.STATE_TRANSITIONS);

   @Override
   public ExampleDesign design(ContractOperation operation, ValueResolution resolution) {
      return ExampleDesign.of(operation.stateExamples(LABEL, resolution).toList());
   }
}
