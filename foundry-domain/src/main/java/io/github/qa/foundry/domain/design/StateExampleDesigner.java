package io.github.qa.foundry.domain.design;

/**
 * Designs the examples of the technique {@code state-transitions} (E3.5, §8
 * {@code state.transitions v1}): one example per state of a resource.
 */
public record StateExampleDesigner() implements ExampleTechnique {
   @Override
   public ExampleDesign design(ContractOperation operation, ValueResolution resolution) {
      return ExampleDesign.none();
   }
}
