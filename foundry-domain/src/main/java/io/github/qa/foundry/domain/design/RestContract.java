package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;

/**
 * The design's own model of a REST contract, built only by the contract reader
 * (E1.11): the API it describes and its paths.
 */
public record RestContract(ApiIdentity api, ContractPaths paths) {
   /** The keys of its operations, in contract order. */
   public List<OperationKey> operationKeys() {
      return paths.operationKeys();
   }

   /** The operation of this key, if the contract declares it. */
   Optional<ContractOperation> operation(OperationKey key) {
      return paths.operation(key);
   }

   /** The examples a technique designs for its operations, in contract order. */
   public ExampleSet exampleSet(Function<ContractOperation, Optional<Example>> technique) {
      return paths.exampleSet(technique);
   }
}
