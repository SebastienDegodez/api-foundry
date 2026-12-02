package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * The technique of declared error responses (E1.2) and of the negative examples
 * they receive (E1.17). Every error response the operation declares gets an
 * example: the validation error response gets one negative per constraint of
 * the request body ({@code constraint-negative}), any other error response one
 * {@code declared-error} example whose path parameters take a value absent from
 * the contract. Their other values follow the value resolution of PRD §9. No
 * example is designed for a status the operation does not declare. Pure and
 * deterministic.
 */
public final class DeclaredErrorDesigner implements ExampleTechnique {
   @Override
   public Stream<Example> examplesOf(ContractOperation operation, ValueResolution resolution) {
      return operation.errorExamples(resolution);
   }
}
