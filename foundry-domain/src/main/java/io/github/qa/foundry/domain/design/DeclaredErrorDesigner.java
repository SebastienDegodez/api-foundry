package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The technique of declared error responses (E1.2) and of the negative examples
 * they receive (E1.17). Every error response the operation declares gets an
 * example: the validation error response gets one negative per constraint of
 * the request body ({@code constraint-negative}), any other error response one
 * {@code declared-error} example whose path parameters take a value absent from
 * the contract. No example is designed for a status the operation does not
 * declare: an operation without error response is reported by a notice. Pure
 * and deterministic.
 */
public record DeclaredErrorDesigner() implements ExampleTechnique {
   @Override
   public ExampleDesign design(ContractOperation operation, ValueResolution resolution) {
      return new ExampleDesign(new ExampleSet(operation.errorExamples(resolution).toList()), List.of(),
            operation.notice().stream().toList());
   }
}
