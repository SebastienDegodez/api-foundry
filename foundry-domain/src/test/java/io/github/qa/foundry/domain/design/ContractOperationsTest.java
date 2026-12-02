package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * A contract holds at least one operation and no operation key twice
 * (docs/architecture/design.md, RestContract): the reader never builds such a
 * contract from the scenarios' documents.
 */
class ContractOperationsTest {
   private static final OperationKey LIST_PASTRIES = new OperationKey("GET /pastry");
   private static final OperationKey READ_PASTRY = new OperationKey("GET /pastry/{name}");

   @Test
   void refusesAContractWithoutOperation() {
      assertThrows(ContractWithoutOperation.class, () -> new ContractOperations(List.of()));
   }

   @Test
   void refusesAContractThatDeclaresAnOperationTwice() {
      DuplicateOperation refusal = assertThrows(DuplicateOperation.class, () -> new ContractOperations(
            List.of(operation(LIST_PASTRIES), operation(READ_PASTRY), operation(READ_PASTRY))));

      assertEquals(READ_PASTRY, refusal.operation());
   }

   @Test
   void keepsTheOperationKeysInContractOrder() {
      ContractOperations operations = new ContractOperations(List.of(operation(READ_PASTRY), operation(LIST_PASTRIES)));

      assertEquals(List.of(READ_PASTRY, LIST_PASTRIES), operations.keys());
   }

   private static ContractOperation operation(OperationKey key) {
      return new ContractOperation(key,
            new OperationSpec(new RequestSpec(ParameterSpecs.none(), Optional.empty()), new ResponseSpecs(List.of())));
   }
}
