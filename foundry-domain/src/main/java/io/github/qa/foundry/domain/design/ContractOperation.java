package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * One operation of a REST contract: its key and what it exchanges, its request
 * and every response it declares.
 */
public record ContractOperation(OperationKey operation, OperationSpec spec) {
   /**
    * The {@code nominal} example of the operation: its request's nominal values
    * and its first declared success response; none without a success response.
    */
   public Optional<Example> nominalExample() {
      ExampleKey key = new ExampleKey(operation, Technique.NOMINAL);
      return spec.nominalExchange().map(exchange -> new Example(key, exchange));
   }
}
