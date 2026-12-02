package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.HashSet;
import java.util.List;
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

   List<OperationKey> keys() {
      return operations.stream().map(ContractOperation::operation).toList();
   }

   ExampleSet exampleSet(Function<ContractOperation, Stream<Example>> techniques) {
      return new ExampleSet(operations.stream().flatMap(techniques).toList());
   }

   List<DesignNotice> notices() {
      return operations.stream().flatMap(operation -> operation.notice().stream()).toList();
   }
}
