package io.github.qa.foundry.application.feature.harimport;

import io.github.qa.foundry.application.design.port.ContractServers;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory double of the contracts' servers: answers the host a scenario
 * serves a contract at. The OpenAPI reader of servers is proven by the
 * foundry-infrastructure tests.
 */
final class InMemoryContractServers implements ContractServers {
   private final Map<String, List<String>> hosts = new HashMap<>();
   private final Map<String, List<String>> queryKeys = new HashMap<>();

   void serve(String documentName, String host) {
      hosts.put(documentName, List.of(host));
   }

   void serveNowhere(String documentName) {
      hosts.put(documentName, List.of());
   }

   void declareQueryKey(String documentName, String name) {
      queryKeys.put(documentName, List.of(name));
   }

   @Override
   public List<String> queryKeysOf(ContractDocument document) {
      return queryKeys.getOrDefault(document.name(), List.of());
   }

   @Override
   public List<String> hostsOf(ContractDocument document) {
      return hosts.getOrDefault(document.name(), List.of());
   }
}
