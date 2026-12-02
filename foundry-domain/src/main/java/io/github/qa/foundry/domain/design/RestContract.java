package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.stream.Stream;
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
    * The examples the techniques design for its operations, in contract order.
    */
   public ExampleSet exampleSet(Function<ContractOperation, Stream<Example>> techniques) {
      return paths.exampleSet(techniques);
   }

   /** What the design reports about its operations, in contract order. */
   public List<DesignNotice> notices() {
      return paths.notices();
   }
}
