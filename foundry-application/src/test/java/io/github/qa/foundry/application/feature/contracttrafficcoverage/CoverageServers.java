package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory double of the contracts' servers: the API keys a scenario declares
 * in the query of a contract, no host. The OpenAPI reader of the security
 * schemes is proven by the foundry-infrastructure tests.
 */
final class CoverageServers implements ContractServers {
   private final Map<String, List<String>> queryKeys = new HashMap<>();

   void declareQueryKey(String documentName, String name) {
      queryKeys.put(documentName, List.of(name));
   }

   @Override
   public List<String> hostsOf(ContractDocument document) {
      return List.of();
   }

   @Override
   public List<String> queryKeysOf(ContractDocument document) {
      return queryKeys.getOrDefault(document.name(), List.of());
   }
}
