package io.github.qa.foundry.application.feature.microckscontracts;

import io.github.qa.foundry.application.design.port.ImportedApiNotFound;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory double of the Microcks gateway: the APIs a scenario imported, or no
 * answer at all once the scenario stops Microcks. The real connector is proven
 * against a Microcks in a container by the foundry-app integration tests (§11
 * Tests).
 */
final class InMemoryMicrocks implements MicrocksContracts {
   private final Map<ApiIdentity, ContractDocument> imported = new LinkedHashMap<>();
   private boolean stopped;

   void importApi(ApiIdentity api, ContractDocument contract) {
      imported.put(api, contract);
   }

   void stop() {
      stopped = true;
   }

   @Override
   public List<ApiIdentity> importedApis() {
      answerIfRunning();
      return List.copyOf(imported.keySet());
   }

   @Override
   public ContractDocument contractOf(ApiIdentity api) {
      answerIfRunning();
      ContractDocument contract = imported.get(api);
      if (contract == null) {
         throw new ImportedApiNotFound(api);
      }
      return contract;
   }

   private void answerIfRunning() {
      if (stopped) {
         throw new MicrocksUnavailable();
      }
   }
}
