package io.github.qa.foundry.domain.design;

/**
 * A test design technique (E1.2), the one extension point of the design: for
 * one operation, the examples it designs, each labelled with the technique and,
 * for a catalogue technique, its versioned algorithm (E1.12), and what it
 * reports instead of inventing an example: the fields it could not cover and
 * the notices on the operation. Each value of an example is resolved with the
 * generation's {@link ValueResolution} (E1.8). Each technique names its
 * examples with its own prefix, so two techniques never name two examples
 * alike. Pure and deterministic. {@link ExampleDesigner} runs an ordered list
 * of techniques; {@link AlgorithmCatalog} gives the technique of each
 * {@link Technique} code.
 */
public interface ExampleTechnique {
   ExampleDesign design(ContractOperation operation, ValueResolution resolution);

   /** What the technique designs for each operation, in contract order. */
   default ExampleDesign design(RestContract contract, ValueResolution resolution) {
      ValueResolution design = resolution.renewed();
      return contract.design(operation -> design(operation, design));
   }
}
