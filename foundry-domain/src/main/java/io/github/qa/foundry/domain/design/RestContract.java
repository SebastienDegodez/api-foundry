package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;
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

   /**
    * The names of every parameter and property the contract declares, in any
    * request or response, at any depth (story #55 AC-03).
    */
   public Stream<String> fieldNames() {
      return paths.operations().fieldNames();
   }

   /** The examples a technique designs for its operations, in contract order. */
   public ExampleSet exampleSet(Function<ContractOperation, Optional<Example>> technique) {
      return paths.exampleSet(technique);
   }
}
