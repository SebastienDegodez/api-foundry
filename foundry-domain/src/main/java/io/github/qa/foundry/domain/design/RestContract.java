package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;
import java.util.stream.Stream;

/**
 * The design's own model of a REST contract, built only by the contract reader
 * (E1.11): the API it describes and its paths.
 */
public record RestContract(ApiIdentity api, ContractPaths paths) {
   /** The keys of its operations, in contract order. */
   public List<OperationKey> operationKeys() {
      return paths.operationKeys();
   }

   /**
    * The names of every parameter and property the contract declares, in any
    * request or response, at any depth (story #55 AC-03).
    */
   public Stream<String> fieldNames() {
      return paths.operations().fieldNames();
   }

   /** The operation of this key, if the contract declares it. */
   Optional<ContractOperation> operation(OperationKey key) {
      return paths.operation(key);
   }

   /** What the techniques design for each operation, joined in contract order. */
   public ExampleDesign design(Function<ContractOperation, ExampleDesign> techniques) {
      return paths.design(techniques);
   }
}
