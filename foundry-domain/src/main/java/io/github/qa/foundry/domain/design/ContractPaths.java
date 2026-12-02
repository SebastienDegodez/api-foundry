package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;

/**
 * What the paths of a contract hold: its operations and the references the
 * reader could not resolve in them.
 */
public record ContractPaths(ContractOperations operations, UnresolvedReferences unresolvedReferences) {
   List<OperationKey> operationKeys() {
      return operations.keys();
   }

   ExampleDesign design(Function<ContractOperation, ExampleDesign> designer) {
      return operations.design(designer);
   }

   ExampleSet exampleSet(Function<ContractOperation, Optional<Example>> technique) {
      return operations.exampleSet(technique);
   }
}
