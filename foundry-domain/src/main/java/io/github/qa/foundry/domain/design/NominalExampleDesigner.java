package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * Designs one {@code nominal} example per operation of a REST contract (E1.2).
 * Pure and deterministic: no clock, randomness or I/O. The response is the
 * operation's first declared success response; each value follows the value
 * resolution of PRD §9 and keeps its origin (E1.8). An operation without a
 * success response gets no example.
 */
public record NominalExampleDesigner() implements ExampleTechnique {
   @Override
   public ExampleDesign design(ContractOperation operation, ValueResolution resolution) {
      return ExampleDesign.of(operation.nominalExample(resolution).stream().toList());
   }
}
