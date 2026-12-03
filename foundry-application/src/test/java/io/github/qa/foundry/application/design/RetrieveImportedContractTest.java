package io.github.qa.foundry.application.design;

import io.github.qa.foundry.application.design.port.ImportedApi;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * {@code RetrieveImportedContract} answers the contract Microcks holds for the
 * chosen API, and refuses an API Microcks does not hold, naming it, so that the
 * entry point says which one (design.md § Refusals,
 * {@code ImportedApiNotFound}).
 */
class RetrieveImportedContractTest {
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final ContractDocument ORDER_CONTRACT = new ContractDocument("Order API-1.3.yaml", "openapi: 3.0.3");
   private static final RetrieveImportedContractHandler RETRIEVE = new RetrieveImportedContractHandler(
         new Imported(Map.of(ORDER_API, ORDER_CONTRACT)));

   @Test
   void theContractOfAnApiMicrocksHoldsIsAnsweredUnchanged() {
      assertEquals(ORDER_CONTRACT, RETRIEVE.handle(new RetrieveImportedContract(ORDER_API)));
   }

   @Test
   void anApiMicrocksDoesNotHoldIsRefusedWithThatApi() {
      ApiIdentity shippingApi = ApiIdentity.of("Shipping API", "4.0");

      ImportedApiNotFound refusal = assertThrows(ImportedApiNotFound.class,
            () -> RETRIEVE.handle(new RetrieveImportedContract(shippingApi)));

      assertEquals(shippingApi, refusal.api());
   }

   private record Imported(Map<ApiIdentity, ContractDocument> contracts) implements MicrocksContracts {
      @Override
      public List<ImportedApi> importedApis() {
         return contracts.keySet().stream().map(ImportedApi::of).toList();
      }

      @Override
      public Optional<ContractDocument> contractOf(ApiIdentity api) {
         return Optional.ofNullable(contracts.get(api));
      }
   }
}
