package io.github.qa.foundry.application.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.RepositoryContractNotFound;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLocation;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * {@code RetrieveRepositoryContract} answers the contract file a branch holds,
 * and refuses a file the repository does not hold, naming its location, so that
 * the entry point says which path, branch and repository (E1.1,
 * {@code RepositoryContractNotFound}).
 */
class RetrieveRepositoryContractTest {
   private static final ContractLocation OPENAPI = ContractLocation.of("payments/order-api", "main", "openapi.yaml");
   private static final ContractDocument ORDER_CONTRACT = new ContractDocument("openapi.yaml", "openapi: 3.0.3");
   private static final RetrieveRepositoryContractHandler RETRIEVE = new RetrieveRepositoryContractHandler(
         location -> Optional.ofNullable(Map.of(OPENAPI, ORDER_CONTRACT).get(location)));

   @Test
   void theFileTheBranchHoldsIsAnsweredUnchanged() {
      assertEquals(ORDER_CONTRACT, RETRIEVE.handle(new RetrieveRepositoryContract(OPENAPI)));
   }

   @Test
   void aFileTheBranchDoesNotHoldIsRefusedWithItsLocation() {
      ContractLocation absent = ContractLocation.of("payments/order-api", "main", "absent.yaml");

      RepositoryContractNotFound refusal = assertThrows(RepositoryContractNotFound.class,
            () -> RETRIEVE.handle(new RetrieveRepositoryContract(absent)));

      assertEquals(absent, refusal.location());
   }
}
