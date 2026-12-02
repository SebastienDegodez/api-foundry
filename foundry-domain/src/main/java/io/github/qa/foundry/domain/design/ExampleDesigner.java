package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples of a REST contract with an ordered list of techniques
 * (E1.2): for each operation in contract order, each technique in list order
 * adds its examples, its coverage gaps and its notices. Pure and deterministic.
 */
public final class ExampleDesigner {
   private final List<ExampleTechnique> techniques;

   public ExampleDesigner(List<ExampleTechnique> techniques) {
      this.techniques = List.copyOf(techniques);
   }

   /**
    * The techniques run when none is selected: {@code nominal}, then the declared
    * errors and their negatives (stories #23 and #10).
    */
   public static ExampleDesigner standard() {
      return new ExampleDesigner(List.of(new NominalExampleDesigner(), new DeclaredErrorDesigner()));
   }

   /**
    * What its techniques design for the contract, each value resolved with
    * {@code resolution} (E1.8).
    */
   public ExampleDesign design(RestContract contract, ValueResolution resolution) {
      return contract.design(operation -> techniques.stream().map(technique -> technique.design(operation, resolution))
            .reduce(ExampleDesign.none(), ExampleDesign::plus));
   }
}
