package io.github.qa.foundry.app.design;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.atomic.AtomicInteger;
import org.junit.jupiter.api.Test;

/**
 * One request reads Microcks once (§11 Isolation, API ownership rule): the
 * imported APIs, and each contract, an absent one included; a read that fails
 * is asked again.
 */
class MicrocksReadsOfRequestTest {
   private static final ApiIdentity ORDER_API = ApiIdentity.of("Order API", "1.3");
   private static final ApiIdentity PASTRY = ApiIdentity.of("API Pastry", "2.0");

   private final MicrocksReadsOfRequest reads = new MicrocksReadsOfRequest();
   private final AtomicInteger calls = new AtomicInteger();

   @Test
   void theImportedApisAreReadOnce() {
      List<ImportedApi> imported = List.of(new ImportedApi(ORDER_API, List.of(), List.of()));

      reads.imported(() -> count(imported));

      assertEquals(imported, reads.imported(() -> count(List.of())));
      assertEquals(1, calls.get());
   }

   @Test
   void eachContractIsReadOnceAnAbsentOneIncluded() {
      ContractDocument order = new ContractDocument("order-api.yaml", "openapi: 3.1.0");

      reads.contract(ORDER_API, api -> count(Optional.of(order)));
      reads.contract(PASTRY, api -> count(Optional.empty()));

      assertEquals(Optional.of(order), reads.contract(ORDER_API, api -> count(Optional.empty())));
      assertEquals(Optional.empty(), reads.contract(PASTRY, api -> count(Optional.of(order))));
      assertEquals(2, calls.get());
   }

   @Test
   void aReadThatFailsIsAskedAgain() {
      assertThrows(MicrocksUnavailable.class, () -> reads.imported(() -> {
         calls.incrementAndGet();
         throw new MicrocksUnavailable();
      }));
      assertThrows(MicrocksUnavailable.class, () -> reads.contract(ORDER_API, api -> {
         calls.incrementAndGet();
         throw new MicrocksUnavailable();
      }));

      assertEquals(List.of(), reads.imported(() -> count(List.of())));
      assertEquals(Optional.empty(), reads.contract(ORDER_API, api -> count(Optional.empty())));
      assertEquals(4, calls.get());
   }

   private <T> T count(T read) {
      calls.incrementAndGet();
      return read;
   }
}
