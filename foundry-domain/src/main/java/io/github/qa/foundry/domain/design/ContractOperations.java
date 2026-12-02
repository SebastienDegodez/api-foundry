package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashSet;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.function.Function;
import java.util.stream.Stream;

/**
 * The operations of a contract, in contract order: at least one, and no
 * operation key twice.
 */
public final class ContractOperations {
   private final List<ContractOperation> operations;

   public ContractOperations(List<ContractOperation> operations) {
      if (operations.isEmpty()) {
         throw new ContractWithoutOperation();
      }
      Set<OperationKey> keys = new HashSet<>();
      operations.stream().map(ContractOperation::operation).filter(key -> !keys.add(key)).findFirst().ifPresent(key -> {
         throw new DuplicateOperation(key);
      });
      this.operations = List.copyOf(operations);
   }

   Optional<ContractOperation> find(OperationKey key) {
      return operations.stream().filter(operation -> operation.operation().equals(key)).findFirst();
   }

   List<OperationKey> keys() {
      return operations.stream().map(ContractOperation::operation).toList();
   }

   Stream<String> fieldNames() {
      return operations.stream().flatMap(operation -> operation.specification().fieldNames());
   }

   ExampleDesign design(Function<ContractOperation, ExampleDesign> techniques) {
      return operations.stream().map(techniques).reduce(ExampleDesign.none(), ExampleDesign::plus);
   }
}
