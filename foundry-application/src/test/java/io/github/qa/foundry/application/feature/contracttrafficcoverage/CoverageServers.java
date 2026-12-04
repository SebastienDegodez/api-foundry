package io.github.qa.foundry.application.feature.contracttrafficcoverage;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * In-memory double of the contracts' servers: the API keys a scenario declares
 * in the query of a contract, no host. The OpenAPI reader of the security
 * schemes is proven by the foundry-infrastructure tests.
 */
final class CoverageServers implements ContractServers {
   private final Map<String, List<String>> queryKeys = new HashMap<>();
   private final Set<String> unreadable = new HashSet<>();

   void declareQueryKey(String documentName, String name) {
      queryKeys.put(documentName, List.of(name));
   }

   /** Reading its keys fails, as a reader that cannot read the document would. */
   void failOn(String documentName) {
      unreadable.add(documentName);
   }

   @Override
   public List<String> hostsOf(ContractDocument document) {
      return List.of();
   }

   @Override
   public List<String> queryKeysOf(ContractDocument document) {
      if (unreadable.contains(document.name())) {
         throw new IllegalStateException("unreadable " + document.name());
      }
      return queryKeys.getOrDefault(document.name(), List.of());
   }
}
