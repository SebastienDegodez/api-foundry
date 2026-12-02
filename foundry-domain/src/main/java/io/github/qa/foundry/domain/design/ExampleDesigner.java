package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples of a REST contract with an ordered list of techniques
 * (E1.2): for each operation in contract order, each technique in list order
 * adds its examples, its coverage gaps and its notices, except an example
 * asking for a stream the operation does not describe (E1.4); such an operation
 * is reported {@code StreamingNotDescribed}. Pure and deterministic.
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
    * {@code resolution} (E1.8), each example of an operation with its own path
    * parameters (PRD §5), less the examples asking for a stream the operation does
    * not describe (E1.4).
    */
   public ExampleDesign design(RestContract contract, ValueResolution resolution) {
      ValueResolution design = resolution.renewed();
      return contract.design(operation -> operation.withoutUndescribedStream(techniques.stream()
            .map(technique -> technique.design(operation, design)).reduce(ExampleDesign.none(), ExampleDesign::plus)));
   }
}
