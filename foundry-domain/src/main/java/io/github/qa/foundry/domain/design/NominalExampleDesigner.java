package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * Designs one {@code nominal} example per operation of a REST contract (E1.2).
 * Pure and deterministic: no clock, randomness or I/O. The response is the
 * operation's first declared success response; each value follows the value
 * resolution of PRD §9 and keeps its origin (E1.8). An operation without a
 * success response gets no example.
 */
public final class NominalExampleDesigner implements ExampleTechnique {
   public ExampleSet design(RestContract contract, ValueResolution resolution) {
      return contract.exampleSet(operation -> examplesOf(operation, resolution));
   }

   @Override
   public Stream<Example> examplesOf(ContractOperation operation, ValueResolution resolution) {
      return operation.nominalExample(resolution).stream();
   }
}
