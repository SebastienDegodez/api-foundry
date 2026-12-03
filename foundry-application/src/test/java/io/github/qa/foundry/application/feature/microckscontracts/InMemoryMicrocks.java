package io.github.qa.foundry.application.feature.microckscontracts;

import io.github.qa.foundry.application.design.port.ImportedApi;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.MicrocksUnavailable;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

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
   public List<ImportedApi> importedApis() {
      answerIfRunning();
      return imported.keySet().stream().map(ImportedApi::of).toList();
   }

   @Override
   public Optional<ContractDocument> contractOf(ApiIdentity api) {
      answerIfRunning();
      return Optional.ofNullable(imported.get(api));
   }

   private void answerIfRunning() {
      if (stopped) {
         throw new MicrocksUnavailable();
      }
   }
}
