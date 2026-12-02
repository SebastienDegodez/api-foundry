package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs the examples of a REST contract with an ordered list of techniques
 * (E1.2): for each operation in contract order, each technique in list order
 * adds its examples, except an example asking for a stream the operation does
 * not describe (E1.4). Also reports what the design does instead of inventing:
 * the operations that declare no error response, those offering a stream they
 * do not describe. Pure and deterministic.
 */
public final class ExampleDesigner {
   private final List<ExampleTechnique> techniques;

   public ExampleDesigner(List<ExampleTechnique> techniques) {
      this.techniques = List.copyOf(techniques);
   }

   /** The techniques of story #10: {@code nominal}, then declared errors. */
   public static ExampleDesigner standard() {
      return new ExampleDesigner(List.of(new NominalExampleDesigner(), new DeclaredErrorDesigner()));
   }

   public ExampleDesign design(RestContract contract) {
      return new ExampleDesign(contract.exampleSet(operation -> techniques.stream()
            .flatMap(technique -> technique.examplesOf(operation)).filter(operation::admits)), contract.notices());
   }
}
