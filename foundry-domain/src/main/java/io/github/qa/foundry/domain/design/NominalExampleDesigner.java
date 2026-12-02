package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * Designs one {@code nominal} example per operation of a REST contract (E1.2).
 * Pure and deterministic: no clock, randomness or I/O. The response is the
 * operation's first declared success response; its body is the response's first
 * declared example, else the value its schema resolves to (rank 1 of PRD §9,
 * {@link SchemaSpec}). An operation without a success response gets no example.
 */
public final class NominalExampleDesigner implements ExampleTechnique {
   public ExampleSet design(RestContract contract) {
      return contract.exampleSet(this::examplesOf);
   }

   @Override
   public Stream<Example> examplesOf(ContractOperation operation) {
      return operation.nominalExample().stream();
   }
}
