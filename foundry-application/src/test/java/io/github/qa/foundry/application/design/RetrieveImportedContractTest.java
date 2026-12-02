package io.github.qa.foundry.application.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * An API Microcks does not hold is refused with the API it was asked for, so
 * that the entry point names it in its message (design.md § Refusals,
 * {@code ImportedApiNotFound}).
 */
class RetrieveImportedContractTest {
   private static final ApiIdentity SHIPPING_API = ApiIdentity.of("Shipping API", "4.0");

   @Test
   void anApiMicrocksDoesNotHoldIsRefusedWithThatApi() {
      MicrocksContracts empty = new MicrocksContracts() {
         @Override
         public List<ApiIdentity> importedApis() {
            return List.of();
         }

         @Override
         public ContractDocument contractOf(ApiIdentity api) {
            throw new ImportedApiNotFound(api);
         }
      };

      ImportedApiNotFound refusal = assertThrows(ImportedApiNotFound.class,
            () -> new RetrieveImportedContractHandler(empty).handle(new RetrieveImportedContract(SHIPPING_API)));

      assertEquals(SHIPPING_API, refusal.api());
   }
}
